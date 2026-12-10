using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;
using AI_FreelanceHub.Web.Repositories;

namespace AI_FreelanceHub.Web.Pages.Client;
[Authorize(Roles="Client")]
public class AssignmentDetailsModel(AssignmentRepository repository, ILogger<AssignmentDetailsModel> logger) : PageModel
{
    public AssignmentItem? Item {get;private set;}
    public string? ErrorMessage {get;private set;}
    public async Task<IActionResult> OnGetAsync(int id)
    {
        if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var userId)) return Challenge();
        try { Item=await repository.GetClientAssignmentAsync(userId,id); return Item==null ? NotFound() : Page(); }
        catch(Exception ex) { logger.LogError(ex,"Unable to load client assignment."); ErrorMessage="Unable to load this assignment."; return Page(); }
    }
    public async Task<IActionResult> OnPostConfirmAsync(int id)
    {
        if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var userId)) return Challenge();
        try {
            Item=await repository.GetClientAssignmentAsync(userId,id);
            if(Item==null) return NotFound();
            bool ok=await repository.ConfirmCompletionAsync(userId,id);
            TempData[ok?"SuccessMessage":"ErrorMessage"]=ok?"Project completion confirmed.":"Completion could not be confirmed. The status may have changed.";
            return RedirectToPage(new {id});
        } catch(Exception ex) { logger.LogError(ex,"Completion confirmation failed."); ErrorMessage="Unable to confirm completion."; return Page(); }
    }
}
