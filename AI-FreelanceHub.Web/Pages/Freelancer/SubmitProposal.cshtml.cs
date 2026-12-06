using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using AI_FreelanceHub.Web.Repositories;

namespace AI_FreelanceHub.Web.Pages.Freelancer;

[Authorize(Roles = "Freelancer")]
public class SubmitProposalModel : PageModel
{
    private readonly ProposalRepository _repository;
    private readonly ILogger<SubmitProposalModel> _logger;
    public SubmitProposalModel(ProposalRepository repository, ILogger<SubmitProposalModel> logger)
    { _repository = repository; _logger = logger; }

    [BindProperty] public int ProjectID { get; set; }
    [BindProperty, Required, Range(typeof(decimal), "0.01", "999999999")]
    public decimal? BidAmount { get; set; }
    [BindProperty, Required, Range(1,3650)] public int? EstimatedDays { get; set; }
    [BindProperty, Required, StringLength(5000)] public string CoverLetter { get; set; } = "";
    public ProposalOpportunity? Opportunity { get; set; }
    public string? ErrorMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int userId)) return Challenge();
        try
        {
            Opportunity = await _repository.GetOpportunityAsync(userId, id);
            if (Opportunity == null) return NotFound();
            ProjectID = id;
            return Page();
        }
        catch (Exception ex) { _logger.LogError(ex,"Unable to load proposal form."); ErrorMessage = "Unable to load this project."; return Page(); }
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int userId)) return Challenge();
        try
        {
            Opportunity = await _repository.GetOpportunityAsync(userId, ProjectID);
            if (Opportunity == null) return NotFound();
            if (!Opportunity.CanSubmit || !ModelState.IsValid) return Page();
            if (decimal.Round(BidAmount!.Value,2) != BidAmount.Value)
            { ModelState.AddModelError(nameof(BidAmount), "Enter no more than two decimal places."); return Page(); }
            if (!await _repository.SubmitProposalAsync(userId, ProjectID, BidAmount.Value, EstimatedDays!.Value, CoverLetter))
            {
                Opportunity = await _repository.GetOpportunityAsync(userId, ProjectID);
                ErrorMessage = "Proposal could not be submitted. Your eligibility or project availability may have changed.";
                return Page();
            }
            TempData["ProposalSuccess"] = "Your proposal was submitted successfully.";
            return RedirectToPage("/ProjectDetails", new { id = ProjectID });
        }
        catch (Exception ex) { _logger.LogError(ex,"Unable to submit proposal."); ErrorMessage = "Unable to submit your proposal. Please try again."; return Page(); }
    }
}
