using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AI_FreelanceHub.Web.Pages
{
    public class IndexModel : PageModel
    {
        // Temporary dashboard statistics
        public int TotalUsers { get; set; } = 44;
        public int TotalProjects { get; set; } = 17;
        public int ActiveProjects { get; set; } = 6;
        public int PendingProposals { get; set; } = 8;

        public void OnGet()
        {
        }
    }
}
