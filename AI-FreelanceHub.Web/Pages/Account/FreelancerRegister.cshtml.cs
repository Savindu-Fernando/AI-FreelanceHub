using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.Sqlite;
using Microsoft.AspNetCore.Identity;

namespace AI_FreelanceHub.Web.Pages.Account
{
    public class FreelancerRegisterModel : PageModel
    {
        private readonly string _connectionString;
        private readonly ILogger<FreelancerRegisterModel> _logger;

        public FreelancerRegisterModel(
            IConfiguration configuration,
            ILogger<FreelancerRegisterModel> logger)
        {
            _connectionString = configuration
                .GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Database connection string not found.");

            _logger = logger;
        }

        [BindProperty]
        [Required(ErrorMessage = "Please enter your first name.")]
        [StringLength(100)]
        public string FirstName { get; set; } = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Please enter your last name.")]
        [StringLength(100)]
        public string LastName { get; set; } = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Please enter your email.")]
        [EmailAddress(ErrorMessage = "Enter a valid email.")]
        public string Email { get; set; } = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Please enter your phone number.")]
        [Phone(ErrorMessage = "Enter a valid phone number.")]
        public string PhoneNumber { get; set; } = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Please enter your country.")]
        public string Country { get; set; } = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Please create a password.")]
        [StringLength(100, MinimumLength = 8)]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Please confirm your password.")]
        [Compare(nameof(Password),
            ErrorMessage = "Passwords do not match.")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = string.Empty;

        [BindProperty]
        public bool AcceptTerms { get; set; }

        public string? SuccessMessage { get; set; }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            // 1. Validate registration form

            if (!AcceptTerms)
            {
                ModelState.AddModelError(
                    nameof(AcceptTerms),
                    "You must accept the terms and conditions.");
            }

            if (!ModelState.IsValid)
            {
                return Page();
            }

            string normalizedEmail =
                Email.Trim().ToLowerInvariant();

            try
            {
                // 2. Open database connection

                await using var connection =
                    new SqliteConnection(_connectionString);

                await connection.OpenAsync();

                using var transaction =
                    connection.BeginTransaction();

                // 3. Check duplicate email

                using var checkCommand =
                    connection.CreateCommand();

                checkCommand.Transaction = transaction;

                checkCommand.CommandText = @"
                    SELECT COUNT(*)
                    FROM UserAccount
                    WHERE Email = @Email COLLATE NOCASE;";

                checkCommand.Parameters.AddWithValue(
                    "@Email", normalizedEmail);

                long existingUser = Convert.ToInt64(
                    await checkCommand.ExecuteScalarAsync());

                if (existingUser > 0)
                {
                    ModelState.AddModelError(
                        nameof(Email),
                        "This email address is already registered.");

                    return Page();
                }

                // 4. Hash password

                var passwordHasher =
                    new PasswordHasher<FreelancerRegisterModel>();

                string passwordHash =
                    passwordHasher.HashPassword(this, Password);

                // 5. Create user account

                using var userCommand =
                    connection.CreateCommand();

                userCommand.Transaction = transaction;

                userCommand.CommandText = @"
                    INSERT INTO UserAccount
                        (Email, PasswordHash, UserRole)
                    VALUES
                        (@Email, @PasswordHash, 'Freelancer')
                    RETURNING UserID;";

                userCommand.Parameters.AddWithValue(
                    "@Email", normalizedEmail);

                userCommand.Parameters.AddWithValue(
                    "@PasswordHash", passwordHash);

                long userId = Convert.ToInt64(
                    await userCommand.ExecuteScalarAsync());

                // 6. Create basic freelancer profile

                using var freelancerCommand =
                    connection.CreateCommand();

                freelancerCommand.Transaction = transaction;

                freelancerCommand.CommandText = @"
                    INSERT INTO Freelancer
                        (UserID, FirstName, LastName,
                         Phone, Country, HourlyRate)
                    VALUES
                        (@UserID, @FirstName, @LastName,
                         @Phone, @Country, 0);";

                freelancerCommand.Parameters.AddWithValue(
                    "@UserID", userId);

                freelancerCommand.Parameters.AddWithValue(
                    "@FirstName", FirstName.Trim());

                freelancerCommand.Parameters.AddWithValue(
                    "@LastName", LastName.Trim());

                freelancerCommand.Parameters.AddWithValue(
                    "@Phone", PhoneNumber.Trim());

                freelancerCommand.Parameters.AddWithValue(
                    "@Country", Country.Trim());

                await freelancerCommand.ExecuteNonQueryAsync();

                // 7. Save both records

                transaction.Commit();

                // 8. Redirect to login

                return RedirectToPage("/Account/Login");
            }
            catch (SqliteException ex)
            {
                _logger.LogError(
                    ex, "Freelancer registration database error.");

                ModelState.AddModelError(
                    string.Empty,
                    "Registration failed. Please try again.");

                return Page();
            }
        }
    }
}
