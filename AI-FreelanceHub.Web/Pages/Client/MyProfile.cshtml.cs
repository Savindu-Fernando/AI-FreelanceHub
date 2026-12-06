using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using AI_FreelanceHub.Web.Repositories;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace AI_FreelanceHub.Web.Pages.Client
{
    [Authorize(Roles = "Client")]
    public class MyProfileModel : PageModel
    {
        private readonly AccountRepository _repository;
        private readonly ILogger<MyProfileModel> _logger;

        public MyProfileModel(
            AccountRepository repository,
            ILogger<MyProfileModel> logger)
        {
            _repository = repository;
            _logger = logger;
        }

        [BindProperty]
        [Required(ErrorMessage = "Enter your organization name.")]
        [StringLength(150)]
        public string OrganizationName { get; set; }
            = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Enter your full name.")]
        [StringLength(100)]
        public string ContactPerson { get; set; }
            = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Enter your phone number.")]
        [Phone(ErrorMessage = "Enter a valid phone number.")]
        [StringLength(30)]
        public string Phone { get; set; }
            = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Enter your country.")]
        [StringLength(100)]
        public string Country { get; set; }
            = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Enter your industry.")]
        [StringLength(100)]
        public string Industry { get; set; }
            = string.Empty;

        public ClientProfile? Profile { get; set; }

        public string? ErrorMessage { get; set; }

        public bool CanEdit =>
            Profile?.AccountStatus == "Active" ||
            Profile?.AccountStatus == "Pending";

        public string Initials
        {
            get
            {
                var names = (Profile?.ContactPerson ?? "")
                    .Split(' ',
                        StringSplitOptions.RemoveEmptyEntries);

                return names.Length == 0
                    ? "C"
                    : string.Concat(
                        names.Take(2).Select(n =>
                            char.ToUpperInvariant(n[0])));
            }
        }

        public async Task<IActionResult> OnGetAsync()
        {
            if (!TryGetUserId(out int userId))
                return Challenge();

            try
            {
                Profile = await _repository
                    .GetClientProfileAsync(userId);

                if (Profile == null)
                    return Forbid();

                OrganizationName = Profile.OrganizationName;
                ContactPerson = Profile.ContactPerson;
                Phone = Profile.Phone;
                Country = Profile.Country;
                Industry = Profile.Industry;

                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex, "Failed to load client profile.");

                ErrorMessage =
                    "Unable to load your profile.";

                return Page();
            }
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!TryGetUserId(out int userId))
                return Challenge();

            try
            {
                Profile = await _repository
                    .GetClientProfileAsync(userId);

                if (Profile == null || !CanEdit)
                    return Forbid();

                if (!ModelState.IsValid)
                    return Page();

                bool updated = await _repository
                    .UpdateClientProfileAsync(
                        userId,
                        OrganizationName,
                        ContactPerson,
                        Phone,
                        Country,
                        Industry
                    );

                if (!updated)
                {
                    ErrorMessage =
                        "Your profile could not be updated.";

                    return Page();
                }

                TempData["SuccessMessage"] =
                    "Your profile has been updated successfully.";

                return RedirectToPage();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex, "Failed to update client profile.");

                ErrorMessage =
                    "Unable to update your profile. Please try again.";

                return Page();
            }
        }

        private bool TryGetUserId(out int userId)
        {
            return int.TryParse(
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier),
                out userId);
        }
    }
}
