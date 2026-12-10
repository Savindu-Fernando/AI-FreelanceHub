using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;
using AI_FreelanceHub.Web.Repositories;

namespace AI_FreelanceHub.Web.Pages.Freelancer;
[Authorize(Roles="Freelancer")]
public class MyAssignmentsModel(AssignmentRepository repository, ILogger<MyAssignmentsModel> logger) : PageModel
{
    public List<AssignmentItem> Assignments {get;private set;}=new();
    public string? ErrorMessage {get;private set;}
    public async Task<IActionResult> OnGetAsync()
    {
        if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var userId)) return Challenge();
        try { Assignments=await repository.GetFreelancerAssignmentsAsync(userId); }
        catch(Exception ex) { logger.LogError(ex,"Unable to load assignments."); ErrorMessage="Unable to load your assignments."; }
        return Page();
    }
}
