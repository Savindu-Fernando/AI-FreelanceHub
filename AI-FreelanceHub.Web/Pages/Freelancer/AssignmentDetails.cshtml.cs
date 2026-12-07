using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;
using AI_FreelanceHub.Web.Repositories;

namespace AI_FreelanceHub.Web.Pages.Freelancer;
[Authorize(Roles="Freelancer")]
public class AssignmentDetailsModel(AssignmentRepository repository, ILogger<AssignmentDetailsModel> logger) : PageModel
{
    public AssignmentItem? Item {get;private set;}
    public string? ErrorMessage {get;private set;}
    [BindProperty] public string? DeliveryNotes {get;set;}
    public async Task<IActionResult> OnGetAsync(int id)
    {
        if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var userId)) return Challenge();
        try { Item=(await repository.GetFreelancerAssignmentsAsync(userId,id)).SingleOrDefault(); return Item==null ? NotFound() : Page(); }
        catch(Exception ex) { logger.LogError(ex,"Unable to load assignment."); ErrorMessage="Unable to load this assignment."; return Page(); }
    }
    public Task<IActionResult> OnPostStartAsync(int id) => ChangeAsync(id,false);
    public Task<IActionResult> OnPostRequestAsync(int id) => ChangeAsync(id,true);
    private async Task<IActionResult> ChangeAsync(int id,bool request)
    {
        if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var userId)) return Challenge();
        try {
            Item=(await repository.GetFreelancerAssignmentsAsync(userId,id)).SingleOrDefault();
            if(Item==null) return NotFound();
            if(request && (string.IsNullOrWhiteSpace(DeliveryNotes) || DeliveryNotes.Trim().Length>5000)) { ErrorMessage="Enter delivery notes of 1 to 5000 characters."; return Page(); }
            bool ok=request ? await repository.RequestCompletionAsync(userId,id,DeliveryNotes!) : await repository.StartWorkAsync(userId,id);
            TempData[ok?"SuccessMessage":"ErrorMessage"]=ok ? (request?"Completion request submitted to the client.":"Work started successfully.") : "Action unavailable. Your assignment or account status may have changed.";
            return RedirectToPage(new {id});
        } catch(Exception ex) { logger.LogError(ex,"Assignment action failed."); ErrorMessage="Unable to update this assignment."; return Page(); }
    }
}
