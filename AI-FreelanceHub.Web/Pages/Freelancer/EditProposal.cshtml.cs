using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;
using AI_FreelanceHub.Web.Repositories;
using System.ComponentModel.DataAnnotations;

namespace AI_FreelanceHub.Web.Pages.Freelancer;

[Authorize(Roles = "Freelancer")]
public class EditProposalModel : PageModel
{
    private readonly ProposalRepository _repository;
    private readonly ILogger<EditProposalModel> _logger;
    public EditProposalModel(ProposalRepository repository,ILogger<EditProposalModel> logger) { _repository=repository;_logger=logger; }
    [BindProperty] public int ProposalID {get;set;}
    [BindProperty,Required,Range(typeof(decimal),"0.01","999999999")] public decimal? BidAmount {get;set;}
    [BindProperty,Required,Range(1,3650)] public int? EstimatedDays {get;set;}
    [BindProperty,Required,StringLength(5000)] public string CoverLetter {get;set;}="";
    public OwnedProposal? Proposal {get;private set;}
    public string? ErrorMessage {get;private set;}
    public async Task<IActionResult> OnGetAsync(int id)
    {
        if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out int userId))return Challenge();
        try { Proposal=(await _repository.GetMyProposalsAsync(userId,id)).FirstOrDefault();
            if(Proposal==null)return NotFound(); ProposalID=id;BidAmount=Proposal.BidAmount;EstimatedDays=Proposal.EstimatedDays;CoverLetter=Proposal.CoverLetter;return Page(); }
        catch(Exception ex){_logger.LogError(ex,"Unable to load proposal.");ErrorMessage="Unable to load proposal.";return Page();}
    }
    public async Task<IActionResult> OnPostAsync()
    {
        if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out int userId))return Challenge();
        try { Proposal=(await _repository.GetMyProposalsAsync(userId,ProposalID)).FirstOrDefault();if(Proposal==null)return NotFound();if(!Proposal.CanManage||!ModelState.IsValid)return Page();
            if(decimal.Round(BidAmount!.Value,2)!=BidAmount.Value){ModelState.AddModelError(nameof(BidAmount),"Enter no more than two decimal places.");return Page();}
            if(!await _repository.UpdateProposalAsync(userId,ProposalID,BidAmount.Value,EstimatedDays!.Value,CoverLetter)){ErrorMessage="Proposal could not be updated. Eligibility may have changed.";return Page();}
            TempData["SuccessMessage"]="Proposal updated successfully.";return RedirectToPage("/Freelancer/MyProposals"); }
        catch(Exception ex){_logger.LogError(ex,"Unable to update proposal.");ErrorMessage="Unable to update proposal.";return Page();}
    }
}
