using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;
using AI_FreelanceHub.Web.Repositories;
namespace AI_FreelanceHub.Web.Pages.Client;
[Authorize(Roles="Client")]
public class MyPaymentsModel : PageModel {
 private readonly PaymentRepository _repo; private readonly ILogger<MyPaymentsModel> _logger;
 public MyPaymentsModel(PaymentRepository repo,ILogger<MyPaymentsModel> logger) {_repo=repo;_logger=logger;}
 public List<MarketplacePayment> History {get;private set;}=new();
 public string? ErrorMessage {get;private set;}
 public List<PaymentDue> Due {get;private set;}=new();
 public async Task<IActionResult> OnGetAsync() {
 if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var uid))return Challenge();
 try { History=await _repo.GetHistoryAsync(uid,"Client"); Due=await _repo.GetDueAsync(uid);  }
 catch(Exception ex){_logger.LogError(ex,"Unable to load payments");ErrorMessage="Unable to load payment information.";} return Page(); }
 public async Task<IActionResult> OnPostPayAsync(int assignmentId,string method) {
 if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var uid))return Challenge();
 try { TempData["PaymentMessage"]=await _repo.InitiateAsync(uid,assignmentId,method)?"Demo payment submitted for verification.":"Payment unavailable or already pending."; }
 catch(Exception ex){_logger.LogError(ex,"Payment initiation failed");TempData["PaymentMessage"]="Unable to submit payment.";} return RedirectToPage(); }
}
