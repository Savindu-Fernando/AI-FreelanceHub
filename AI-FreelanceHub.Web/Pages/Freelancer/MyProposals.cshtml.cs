using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;
using AI_FreelanceHub.Web.Repositories;
using System.ComponentModel.DataAnnotations;

namespace AI_FreelanceHub.Web.Pages.Freelancer;

[Authorize(Roles = "Freelancer")]
public class MyProposalsModel : PageModel
{
    private readonly ProposalRepository _repository;
    private readonly ILogger<MyProposalsModel> _logger;
    public MyProposalsModel(ProposalRepository repository, ILogger<MyProposalsModel> logger)
    { _repository=repository; _logger=logger; }
    public List<OwnedProposal> Proposals { get; private set; } = new();
    public string? ErrorMessage { get; private set; }
    public async Task<IActionResult> OnGetAsync()
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out int userId)) return Challenge();
        try { Proposals=await _repository.GetMyProposalsAsync(userId); }
        catch(Exception ex) { _logger.LogError(ex,"Unable to load proposals."); ErrorMessage="Unable to load your proposals."; }
        return Page();
    }
    public async Task<IActionResult> OnPostWithdrawAsync(int proposalId)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out int userId)) return Challenge();
        try {
            if (await _repository.WithdrawProposalAsync(userId,proposalId)) TempData["SuccessMessage"]="Proposal withdrawn successfully.";
            else TempData["ErrorMessage"]="This proposal can no longer be withdrawn.";
        } catch(Exception ex) { _logger.LogError(ex,"Unable to withdraw proposal."); TempData["ErrorMessage"]="Unable to withdraw proposal. Please try again."; }
        return RedirectToPage();
    }
}
