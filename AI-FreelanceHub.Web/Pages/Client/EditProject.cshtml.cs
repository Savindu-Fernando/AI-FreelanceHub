using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using AI_FreelanceHub.Web.Repositories;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace AI_FreelanceHub.Web.Pages.Client
{
    [Authorize(Roles = "Client")]
    public class EditProjectModel : PageModel
    {
        private readonly ProjectRepository _repository;
        private readonly ILogger<EditProjectModel> _logger;

        public EditProjectModel(
            ProjectRepository repository,
            ILogger<EditProjectModel> logger)
        {
            _repository = repository;
            _logger = logger;
        }

        [BindProperty]
        public int ProjectID { get; set; }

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
        public List<ProjectSkillInput> Requirements { get; set; }
            = new();

        public List<SkillOption> AvailableSkills { get; set; }
            = new();

        public bool CanEdit { get; set; }

        public string? ErrorMessage { get; set; }

        // Load existing project information.
        public async Task<IActionResult> OnGetAsync(int id)
        {
            if (!TryGetUserId(out int userId))
                return Challenge();

            if (id <= 0)
                return NotFound();

            try
            {
                var project = await _repository
                    .GetProjectForEditAsync(userId, id);

                if (project == null)
                {
                    CanEdit = false;

                    ErrorMessage =
                        "This project is unavailable or cannot be edited.";

                    return Page();
                }

                // Populate existing project details.
                ProjectID = project.ProjectID;
                Title = project.Title;
                Description = project.Description;
                Budget = project.Budget;
                Deadline = project.Deadline;
                Requirements = project.Requirements;

                // Load available AI skills.
                AvailableSkills = await _repository.GetSkillsAsync();

                if (Requirements.Count == 0)
                {
                    Requirements.Add(new ProjectSkillInput());
                }

                CanEdit = true;

                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex, "Failed to load project for editing.");

                ErrorMessage =
                    "Unable to load the project. Please try again.";

                CanEdit = false;

                return Page();
            }
        }

        // Save updated project information.
        public async Task<IActionResult> OnPostAsync()
        {
            if (!TryGetUserId(out int userId))
                return Challenge();

            if (ProjectID <= 0)
                return NotFound();

            try
            {
                // Verify ownership and editing eligibility.
                var existingProject = await _repository
                    .GetProjectForEditAsync(userId, ProjectID);

                if (existingProject == null)
                {
                    CanEdit = false;

                    ErrorMessage =
                        "This project is unavailable or can no longer be edited.";

                    return Page();
                }

                AvailableSkills = await _repository.GetSkillsAsync();

                CanEdit = true;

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
                        "Duplicate skills are not allowed.");
                }

                if (!ModelState.IsValid)
                    return Page();

                // Call stored procedure equivalent.
                bool updated = await _repository.UpdateProjectAsync(
                    userId,
                    ProjectID,
                    Title,
                    Description,
                    Budget!.Value,
                    Deadline!.Value,
                    Requirements
                );

                if (!updated)
                {
                    CanEdit = false;

                    ErrorMessage =
                        "This project can no longer be edited.";

                    return Page();
                }

                TempData["SuccessMessage"] =
                    "Your project has been updated successfully.";

                return RedirectToPage("/Client/MyProjects");
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError(
                    string.Empty, ex.Message);

                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update project.");

                ErrorMessage =
                    "Unable to update the project. Please try again.";

                return Page();
            }
        }

        private bool TryGetUserId(out int userId)
        {
            return int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out userId);
        }
    }
}
