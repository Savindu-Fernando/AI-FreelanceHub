using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using AI_FreelanceHub.Web.Repositories;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace AI_FreelanceHub.Web.Pages.Client
{
    [Authorize(Roles = "Client")]
    public class PostProjectModel : PageModel
    {
        private readonly ProjectRepository _repository;
        private readonly ILogger<PostProjectModel> _logger;

        public PostProjectModel(
            ProjectRepository repository,
            ILogger<PostProjectModel> logger)
        {
            _repository = repository;
            _logger = logger;
        }

        [BindProperty]
        [Required(ErrorMessage = "Enter a project title.")]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Enter a project description.")]
        public string Description { get; set; } = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Enter a project budget.")]
        public decimal? Budget { get; set; }

        [BindProperty]
        [Required(ErrorMessage = "Select a project deadline.")]
        [DataType(DataType.Date)]
        public DateTime? Deadline { get; set; }

        [BindProperty]
        public List<ProjectSkillInput> Requirements { get; set; } = new();

        public List<SkillOption> AvailableSkills { get; set; } = new();

        public bool CanPost { get; set; }

        public string? ErrorMessage { get; set; }

        // Load the page.
        public async Task<IActionResult> OnGetAsync()
        {
            if (!TryGetUserId(out int userId))
                return Challenge();

            try
            {
                CanPost = await _repository
                    .GetActiveClientIdAsync(userId) != null;

                AvailableSkills = await _repository.GetSkillsAsync();

                Requirements.Add(new ProjectSkillInput());

                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load Post Project page.");

                ErrorMessage = "Unable to load the page. Please try again.";

                CanPost = false;

                return Page();
            }
        }

        // Handle form submission.
        public async Task<IActionResult> OnPostAsync()
        {
            if (!TryGetUserId(out int userId))
                return Challenge();

            try
            {
                CanPost = await _repository
                    .GetActiveClientIdAsync(userId) != null;

                AvailableSkills = await _repository.GetSkillsAsync();

                if (!CanPost)
                {
                    ErrorMessage =
                        "Your client account must be active to publish projects.";

                    return Page();
                }

                // Validate budget.
                if (Budget.HasValue && Budget.Value <= 0)
                {
                    ModelState.AddModelError(
                        nameof(Budget),
                        "Budget must be greater than zero.");
                }

                // Validate deadline.
                if (Deadline.HasValue &&
                    Deadline.Value.Date <= DateTime.Today)
                {
                    ModelState.AddModelError(
                        nameof(Deadline),
                        "Select a future deadline.");
                }

                // Validate required skills.
                if (Requirements.Count == 0)
                {
                    ModelState.AddModelError(
                        nameof(Requirements),
                        "Select at least one required skill.");
                }

                if (Requirements.Any(r =>
                    !AvailableSkills.Any(s => s.SkillID == r.SkillID)))
                {
                    ModelState.AddModelError(
                        nameof(Requirements),
                        "Please select valid AI skills.");
                }

                // Prevent duplicate skills.
                if (Requirements.Select(r => r.SkillID)
                    .Distinct().Count() != Requirements.Count)
                {
                    ModelState.AddModelError(
                        nameof(Requirements),
                        "You cannot select the same skill more than once.");
                }

                if (!ModelState.IsValid)
                    return Page();

                // Call our stored procedure equivalent.
                int projectId = await _repository.CreateProjectAsync(
                    userId,
                    Title,
                    Description,
                    Budget!.Value,
                    Deadline!.Value,
                    Requirements
                );

                // Redirect to the newly created project.
                return RedirectToPage(
                    "/ProjectDetails",
                    new { id = projectId });
            }
            catch (UnauthorizedAccessException)
            {
                CanPost = false;

                ErrorMessage =
                    "Your account is not permitted to publish projects.";

                return Page();
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);

                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create project.");

                ErrorMessage =
                    "Unable to publish your project. Please try again.";

                return Page();
            }
        }

        // Retrieve the authenticated user's ID.
        private bool TryGetUserId(out int userId)
        {
            return int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out userId);
        }
    }
}
