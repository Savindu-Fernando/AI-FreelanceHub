using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AI_FreelanceHub.Web.Pages.Account
{
    public class ChooseRoleModel : PageModel
    {
        [BindProperty]
        public string SelectedRole { get; set; } = "Client";

        public IActionResult OnPost()
        {
            if (SelectedRole != "Client" && SelectedRole != "Freelancer")
            {
                ModelState.AddModelError("", "Please select a valid account type.");
                return Page();
            }

            if (SelectedRole == "Client")
            {
                return RedirectToPage("/Account/ClientRegister");
            }

            return RedirectToPage("/Account/FreelancerRegister");
        }
    }
}
