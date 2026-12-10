using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using AI_FreelanceHub.Web.Repositories;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace AI_FreelanceHub.Web.Pages.Account
{
    [Authorize(Roles = "Client,Freelancer")]
    public class SettingsModel : PageModel
    {
        private readonly AccountRepository _repository;
        private readonly ILogger<SettingsModel> _logger;

        public SettingsModel(
            AccountRepository repository,
            ILogger<SettingsModel> logger)
        {
            _repository = repository;
            _logger = logger;
        }

        public string CurrentEmail { get; set; }
            = string.Empty;

        public string? ErrorMessage { get; set; }

        [BindProperty]
        public string? NewEmail { get; set; }

        [BindProperty]
        public string? EmailPassword { get; set; }

        [BindProperty]
        public string? CurrentPassword { get; set; }

        [BindProperty]
        public string? NewPassword { get; set; }

        [BindProperty]
        public string? ConfirmPassword { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            if (!TryGetUserId(out int userId))
                return Challenge();

            var account = await _repository.GetAccountAsync(userId);

            if (account == null)
                return Forbid();

            CurrentEmail = account.Email;

            return Page();
        }

        // Handle email updates.
        public async Task<IActionResult> OnPostUpdateEmailAsync()
        {
            if (!TryGetUserId(out int userId))
                return Challenge();

            try
            {
                var account = await _repository
                    .GetAccountAsync(userId);

                if (account == null)
                    return Forbid();

                CurrentEmail = account.Email;

                if (string.IsNullOrWhiteSpace(NewEmail) ||
                    NewEmail.Length > 254 ||
                    !new EmailAddressAttribute().IsValid(NewEmail))
                {
                    ErrorMessage = "Enter a valid email address.";
                    return Page();
                }

                if (string.IsNullOrWhiteSpace(EmailPassword))
                {
                    ErrorMessage = "Enter your current password.";
                    return Page();
                }

                string? error = await _repository.UpdateEmailAsync(
                    userId,
                    NewEmail,
                    EmailPassword);

                if (error != null)
                {
                    ErrorMessage = error;
                    return Page();
                }

                // Require login with the updated email address.
                await HttpContext.SignOutAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme);

                TempData["SuccessMessage"] =
                    "Email updated successfully. Please log in using your new email.";

                return RedirectToPage("/Account/Login");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update email.");

                ErrorMessage =
                    "Unable to update your email. Please try again.";

                return Page();
            }
        }

        // Handle password updates.
        public async Task<IActionResult> OnPostUpdatePasswordAsync()
        {
            if (!TryGetUserId(out int userId))
                return Challenge();

            try
            {
                var account = await _repository
                    .GetAccountAsync(userId);

                if (account == null)
                    return Forbid();

                CurrentEmail = account.Email;

                if (string.IsNullOrWhiteSpace(CurrentPassword))
                {
                    ErrorMessage = "Enter your current password.";
                    return Page();
                }

                if (string.IsNullOrWhiteSpace(NewPassword) ||
                    NewPassword.Length < 8 ||
                    NewPassword.Length > 128)
                {
                    ErrorMessage =
                        "Your new password must contain between 8 and 128 characters.";

                    return Page();
                }

                if (NewPassword != ConfirmPassword)
                {
                    ErrorMessage =
                        "Your new passwords do not match.";

                    return Page();
                }

                string? error =
                    await _repository.UpdatePasswordAsync(
                        userId,
                        CurrentPassword,
                        NewPassword);

                if (error != null)
                {
                    ErrorMessage = error;
                    return Page();
                }

                await HttpContext.SignOutAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme);

                TempData["SuccessMessage"] =
                    "Password updated successfully. Please log in again.";

                return RedirectToPage("/Account/Login");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update password.");

                ErrorMessage =
                    "Unable to update your password. Please try again.";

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
