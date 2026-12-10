using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;
using AI_FreelanceHub.Web.Repositories;

namespace AI_FreelanceHub.Web.Pages.Client;

[Authorize(Roles="Client")]
public class ViewProposalsModel : PageModel
{
    private readonly ProposalRepository _repository;
    private readonly ILogger<ViewProposalsModel> _logger;
    public ViewProposalsModel(ProposalRepository repository,ILogger<ViewProposalsModel> logger)
    { _repository=repository; _logger=logger; }
    public ClientProposalProject? Project { get; private set; }
    public string? ErrorMessage { get; private set; }
    public async Task<IActionResult> OnGetAsync(int id)
    {
        if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out int userId)) return Challenge();
        try { Project=await _repository.GetClientProposalProjectAsync(userId,id); return Project==null ? NotFound() : Page(); }
        catch(Exception ex) { _logger.LogError(ex,"Unable to load client proposals."); ErrorMessage="Unable to load proposals. Please try again."; return Page(); }
    }
    public Task<IActionResult> OnPostAcceptAsync(int projectId,int proposalId,decimal expectedBid,int expectedDays,string? expectedLetter)
        => DecideAsync(projectId,proposalId,true,expectedBid,expectedDays,expectedLetter ?? "");
    public Task<IActionResult> OnPostRejectAsync(int projectId,int proposalId)
        => DecideAsync(projectId,proposalId,false,0,0,"");
    private async Task<IActionResult> DecideAsync(int projectId,int proposalId,bool accept,decimal bid,int days,string letter)
    {
        if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out int userId)) return Challenge();
        if(projectId<=0 || proposalId<=0 || !ModelState.IsValid) return BadRequest();
        try
        {
            var changed=accept ? await _repository.AcceptClientProposalAsync(userId,projectId,proposalId,bid,days,letter)
                : await _repository.RejectClientProposalAsync(userId,projectId,proposalId);
            if(changed) TempData["SuccessMessage"]=accept ? "Proposal accepted. Assignment created successfully." : "Proposal rejected.";
            else TempData["ErrorMessage"]="This proposal could not be updated. Its terms, status or account eligibility may have changed.";
        }
        catch(Exception ex) { _logger.LogError(ex,"Unable to update proposal {ProposalID}.",proposalId); TempData["ErrorMessage"]="Unable to update the proposal. Please try again."; }
        return RedirectToPage(new { id=projectId });
    }
}
