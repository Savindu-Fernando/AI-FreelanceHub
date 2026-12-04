
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AI_FreelanceHub.Web.Pages.Account
{
    public class ClientRegisterModel : PageModel
    {
        [BindProperty]
        [Required(ErrorMessage = "Please enter your full name.")]
        public string FullName { get; set; } = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Please enter your email address.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        public string Email { get; set; } = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Please enter your phone number.")]
        public string PhoneNumber { get; set; } = string.Empty;

        [BindProperty]
        public string? OrganizationName { get; set; }

        [BindProperty]
        [Required(ErrorMessage = "Please enter a password.")]
        [MinLength(8, ErrorMessage = "Password must contain at least 8 characters.")]
        public string Password { get; set; } = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Please confirm your password.")]
        [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [BindProperty]
        public bool AcceptTerms { get; set; }

        public string? SuccessMessage { get; set; }

        public void OnGet()
        {
        }

        public IActionResult OnPost()
        {
            if (!AcceptTerms)
            {
                ModelState.AddModelError(
                    nameof(AcceptTerms),
                    "You must accept the terms and conditions."
                );
            }

            if (!ModelState.IsValid)
            {
                return Page();
            }

            SuccessMessage =
                "Your registration form passed validation. Account creation will be connected to the database later.";

            return Page();
        }
    }
}

