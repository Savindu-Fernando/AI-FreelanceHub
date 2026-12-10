using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;
using AI_FreelanceHub.Web.Repositories;
namespace AI_FreelanceHub.Web.Pages.Dashboard;
[Authorize(Roles="Admin")]
public class VerifyPaymentModel : PageModel {
 private readonly PaymentRepository _repo; private readonly ILogger<VerifyPaymentModel> _logger;
 public VerifyPaymentModel(PaymentRepository repo,ILogger<VerifyPaymentModel> logger) {_repo=repo;_logger=logger;}
 public List<MarketplacePayment> History {get;private set;}=new();
 public string? ErrorMessage {get;private set;}
 
 public async Task<IActionResult> OnGetAsync(int id) {
 if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var uid))return Challenge();
 try { History=await _repo.GetHistoryAsync(uid,"Admin",id);  if(History.Count==0)return NotFound(); }
 catch(Exception ex){_logger.LogError(ex,"Unable to load payments");ErrorMessage="Unable to load payment information.";} return Page(); }
 public async Task<IActionResult> OnPostVerifyAsync(int id,string decision) {
 if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var uid))return Challenge();
 if(decision is not ("approve" or "reject"))return BadRequest();
 try { TempData["PaymentMessage"]=await _repo.VerifyAsync(uid,id,decision=="approve")?"Payment updated.":"Payment unavailable or already processed."; }
 catch(Exception ex){_logger.LogError(ex,"Payment verification failed");TempData["PaymentMessage"]="Unable to verify payment.";} return RedirectToPage(new {id}); }
}
