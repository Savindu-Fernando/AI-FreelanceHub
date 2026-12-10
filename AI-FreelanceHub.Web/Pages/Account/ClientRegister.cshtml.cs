
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.Sqlite;
using Microsoft.AspNetCore.Identity;

namespace AI_FreelanceHub.Web.Pages.Account
{
    public class ClientRegisterModel : PageModel
    {
        private readonly string _connectionString;

        // Constructor - Get database connection string
        public ClientRegisterModel(IConfiguration configuration)
        {
            _connectionString = configuration
                .GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Database connection string not found.");
        }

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
        [Required(ErrorMessage = "Please enter your country.")]
        public string Country { get; set; } = string.Empty;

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

        public async Task<IActionResult> OnPostAsync()
        {
            // 1. Validate the registration form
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

            // 2. Open database connection
            await using var connection =
                new SqliteConnection(_connectionString);

            await connection.OpenAsync();

            using var transaction = connection.BeginTransaction();

            string normalizedEmail = Email.Trim().ToLowerInvariant();

            try
            {
                // 3. Check whether email already exists
                using var checkCommand = connection.CreateCommand();

                checkCommand.Transaction = transaction;

                checkCommand.CommandText = @"
                    SELECT COUNT(*)
                    FROM UserAccount
                    WHERE Email = @Email COLLATE NOCASE";

                checkCommand.Parameters.AddWithValue(
                    "@Email", normalizedEmail);

                long existingUser = Convert.ToInt64(
                    await checkCommand.ExecuteScalarAsync());

                if (existingUser > 0)
                {
                    transaction.Rollback();

                    ModelState.AddModelError(
                        nameof(Email),
                        "This email address is already registered.");

                    return Page();
                }

                // 4. Hash the password
                var passwordHasher =
                    new PasswordHasher<ClientRegisterModel>();

                string passwordHash =
                    passwordHasher.HashPassword(this, Password);

                // 5. Insert into UserAccount table
                using var userCommand = connection.CreateCommand();

                userCommand.Transaction = transaction;

                userCommand.CommandText = @"
                    INSERT INTO UserAccount
                        (Email, PasswordHash, UserRole)
                    VALUES
                        (@Email, @PasswordHash, 'Client')
                    RETURNING UserID;";

                userCommand.Parameters.AddWithValue(
                    "@Email", normalizedEmail);

                userCommand.Parameters.AddWithValue(
                    "@PasswordHash", passwordHash);

                long userId = Convert.ToInt64(
                    await userCommand.ExecuteScalarAsync());

                // 6. Insert into Client table
                using var clientCommand = connection.CreateCommand();

                clientCommand.Transaction = transaction;

                clientCommand.CommandText = @"
                    INSERT INTO Client
                        (UserID, OrganizationName,
                         ContactPerson, Phone, Country)
                    VALUES
                        (@UserID, @OrganizationName,
                         @ContactPerson, @Phone, @Country);";

                clientCommand.Parameters.AddWithValue(
                    "@UserID", userId);

                clientCommand.Parameters.AddWithValue(
                    "@OrganizationName",
                    string.IsNullOrWhiteSpace(OrganizationName)
                        ? FullName.Trim()
                        : OrganizationName.Trim());

                clientCommand.Parameters.AddWithValue(
                    "@ContactPerson", FullName.Trim());

                clientCommand.Parameters.AddWithValue(
                    "@Phone", PhoneNumber.Trim());

                clientCommand.Parameters.AddWithValue(
                    "@Country", Country.Trim());

                await clientCommand.ExecuteNonQueryAsync();

                // 7. Save both database records
                transaction.Commit();
            }
            catch (SqliteException)
            {
                transaction.Rollback();

                ModelState.AddModelError(
                    string.Empty,
                    "Registration failed. Please try again.");

                return Page();
            }

            // 8. Redirect to login page
            return RedirectToPage("/Account/Login");
        }
    }
}
