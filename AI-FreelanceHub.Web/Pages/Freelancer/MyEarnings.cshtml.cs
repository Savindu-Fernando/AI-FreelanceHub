using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;
using AI_FreelanceHub.Web.Repositories;
namespace AI_FreelanceHub.Web.Pages.Freelancer;
[Authorize(Roles="Freelancer")]
public class MyEarningsModel : PageModel {
 private readonly PaymentRepository _repo; private readonly ILogger<MyEarningsModel> _logger;
 public MyEarningsModel(PaymentRepository repo,ILogger<MyEarningsModel> logger) {_repo=repo;_logger=logger;}
 public List<MarketplacePayment> History {get;private set;}=new();
 public string? ErrorMessage {get;private set;}
 
 public async Task<IActionResult> OnGetAsync() {
 if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var uid))return Challenge();
 try { History=await _repo.GetHistoryAsync(uid,"Freelancer");   }
 catch(Exception ex){_logger.LogError(ex,"Unable to load payments");ErrorMessage="Unable to load payment information.";} return Page(); }
 
}
