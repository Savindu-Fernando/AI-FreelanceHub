
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using AI_FreelanceHub.Web.Repositories;
using System.Security.Claims;

namespace AI_FreelanceHub.Web.Pages.Client
{
    [Authorize(Roles = "Client")]
    public class MyProjectsModel : PageModel
    {
        private readonly ProjectRepository _repository;
        private readonly ILogger<MyProjectsModel> _logger;

        public MyProjectsModel(
            ProjectRepository repository,
            ILogger<MyProjectsModel> logger)
        {
            _repository = repository;
            _logger = logger;
        }

        public List<ClientProjectItem> Projects { get; set; } = new();

        public string? ErrorMessage { get; set; }

        public int TotalProjects => Projects.Count;

        public int OpenProjects => Projects.Count(
            p => p.ProjectStatus == "Open");

        public int InProgressProjects => Projects.Count(
            p => p.ProjectStatus == "Assigned" ||
                 p.ProjectStatus == "In Progress");

        public int CompletedProjects => Projects.Count(
            p => p.ProjectStatus == "Completed");

        public int CancelledProjects => Projects.Count(
            p => p.ProjectStatus == "Cancelled");

        public async Task<IActionResult> OnGetAsync()
        {
            if (!int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int userId))
            {
                return Challenge();
            }

            try
            {
                Projects = await _repository
                    .GetClientProjectsAsync(userId);

                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex, "Failed to load client projects.");

                ErrorMessage =
                    "Unable to load your projects. Please try again.";

                return Page();
            }
        }

        public async Task<IActionResult> OnPostCancelAsync(
            int projectId)
        {
            if (!int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int userId))
            {
                return Challenge();
            }

            if (projectId <= 0)
                return NotFound();

            try
            {
                bool cancelled = await _repository
                    .CancelProjectAsync(userId, projectId);

                if (cancelled)
                {
                    TempData["SuccessMessage"] =
                        "Your project has been cancelled successfully.";
                }
                else
                {
                    TempData["ErrorMessage"] =
                        "This project is unavailable or cannot be cancelled.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex, "Failed to cancel project.");

                TempData["ErrorMessage"] =
                    "Unable to cancel the project. Please try again.";
            }

            return RedirectToPage("/Client/MyProjects");
        }

    }
}
