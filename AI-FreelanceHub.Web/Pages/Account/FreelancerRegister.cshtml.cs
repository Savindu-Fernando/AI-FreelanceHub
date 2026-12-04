using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AI_FreelanceHub.Web.Pages.Account
{
    public class FreelancerRegisterModel : PageModel
    {
        [BindProperty]
        [Required(ErrorMessage = "Please enter your full name.")]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Please enter your email address.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        public string Email { get; set; } = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Please enter your phone number.")]
        [Phone(ErrorMessage = "Please enter a valid phone number.")]
        public string PhoneNumber { get; set; } = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Please enter your professional title.")]
        [StringLength(100)]
        public string ProfessionalTitle { get; set; } = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Please write a short professional bio.")]
        [StringLength(500, MinimumLength = 20,
            ErrorMessage = "Your bio must be between 20 and 500 characters.")]
        public string Bio { get; set; } = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Please enter your AI skills.")]
        public string Skills { get; set; } = string.Empty;

        [BindProperty]
        [Range(0, 50, ErrorMessage = "Enter experience between 0 and 50 years.")]
        public int YearsOfExperience { get; set; }

        [BindProperty]
        [Range(1, 10000, ErrorMessage = "Enter a valid hourly rate.")]
        public decimal HourlyRate { get; set; }

        [BindProperty]
        [Required(ErrorMessage = "Please create a password.")]
        [StringLength(100, MinimumLength = 8,
            ErrorMessage = "Password must contain at least 8 characters.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Please confirm your password.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Password),
            ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [BindProperty]
        [Range(typeof(bool), "true", "true",
            ErrorMessage = "You must accept the terms and conditions.")]
        public bool AcceptTerms { get; set; }

        public string? SuccessMessage { get; set; }

        public void OnGet()
        {
        }

        public IActionResult OnPost()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            // Database integration will be added later.
            SuccessMessage =
                "Your registration form passed validation. Account creation will be connected to the database later.";

            ModelState.Clear();
            return Page();
        }
    }
}
