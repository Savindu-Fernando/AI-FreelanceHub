
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using AI_FreelanceHub.Web.Repositories;

namespace AI_FreelanceHub.Web.Pages.Dashboard
{
    [Authorize(Roles = "Admin")]
    public class ProjectProposalMonitoringModel : PageModel
    {
        private readonly AdminMonitoringRepository _repository;
        private readonly ILogger<ProjectProposalMonitoringModel> _logger;

        public ProjectProposalMonitoringModel(
            AdminMonitoringRepository repository,
            ILogger<ProjectProposalMonitoringModel> logger)
        {
            _repository = repository;
            _logger = logger;
        }

        public List<AdminProjectItem> Projects { get; set; } = new();

        public List<AdminProposalItem> Proposals { get; set; } = new();

        public string? ErrorMessage { get; set; }

        public int TotalProjects => Projects.Count;

        public int OpenProjects =>
            Projects.Count(p => p.ProjectStatus == "Open");

        public int InProgressProjects =>
            Projects.Count(p =>
                p.ProjectStatus == "Assigned" ||
                p.ProjectStatus == "In Progress");

        public int CompletedProjects =>
            Projects.Count(p => p.ProjectStatus == "Completed");

        public int TotalProposals =>
            Proposals.Count(p => p.ProposalStatus != "Withdrawn");

        public int PendingProposals =>
            Proposals.Count(p => p.ProposalStatus == "Pending");

        public async Task<IActionResult> OnGetAsync()
        {
            try
            {
                Projects = await _repository.GetProjectsAsync();
                Proposals = await _repository.GetProposalsAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unable to load Admin project and proposal monitoring data.");

                ErrorMessage =
                    "Unable to load project and proposal information. Please try again.";
            }

            return Page();
        }
    }
}
