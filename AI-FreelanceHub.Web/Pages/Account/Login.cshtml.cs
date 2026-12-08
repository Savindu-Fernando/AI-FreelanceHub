using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;

namespace AI_FreelanceHub.Web.Pages.Account
{
    public class LoginModel : PageModel
    {
        private readonly string _connectionString;
        private readonly ILogger<LoginModel> _logger;

        public LoginModel(
            IConfiguration configuration,
            ILogger<LoginModel> logger)
        {
            _connectionString = configuration
                .GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Database connection string not found.");

            _logger = logger;
        }

        [BindProperty]
        [Required(ErrorMessage = "Please enter your email address.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        public string Email { get; set; } = string.Empty;

        [BindProperty]
        [Required(ErrorMessage = "Please enter your password.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [BindProperty]
        public bool RememberMe { get; set; }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            // 1. Validate login form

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

                // 3. Retrieve user account

                using var command = connection.CreateCommand();

                command.CommandText = @"
                    SELECT UserID, Email, PasswordHash,
                           UserRole, IsActive
                    FROM UserAccount
                    WHERE Email = @Email COLLATE NOCASE;";

                command.Parameters.AddWithValue(
                    "@Email", normalizedEmail);

                long userId;
                string userEmail;
                string storedPasswordHash;
                string userRole;
                bool isActive;

                await using (var reader =
                    await command.ExecuteReaderAsync())
                {
                    // Check whether account exists

                    if (!await reader.ReadAsync())
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            "Invalid email or password.");

                        return Page();
                    }

                    // Retrieve account information

                    userId = reader.GetInt64(0);
                    userEmail = reader.GetString(1);
                    storedPasswordHash = reader.GetString(2);
                    userRole = reader.GetString(3);
                    isActive = reader.GetBoolean(4);
                }

                // 4. Verify password

                var passwordHasher =
                    new PasswordHasher<LoginModel>();

                PasswordVerificationResult result;

                try
                {
                    result = passwordHasher.VerifyHashedPassword(
                        this,
                        storedPasswordHash,
                        Password);
                }
                catch (FormatException)
                {
                    result = PasswordVerificationResult.Failed;
                }

                if (result == PasswordVerificationResult.Failed)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Invalid email or password.");

                    return Page();
                }

                // 5. Check account status

                if (!isActive)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Your account is inactive.");

                    return Page();
                }

                // 6. Update LastLogin in database

                using var updateCommand =
                    connection.CreateCommand();

                updateCommand.CommandText = @"
                    UPDATE UserAccount
                    SET LastLogin = CURRENT_TIMESTAMP
                    WHERE UserID = @UserID;";

                updateCommand.Parameters.AddWithValue(
                    "@UserID", userId);

                await updateCommand.ExecuteNonQueryAsync();

                // 7. Create user claims

                var claims = new List<Claim>
                {
                    new Claim(
                        ClaimTypes.NameIdentifier,
                        userId.ToString()),

                    new Claim(
                        ClaimTypes.Name,
                        userEmail),

                    new Claim(
                        ClaimTypes.Email,
                        userEmail),

                    new Claim(
                        ClaimTypes.Role,
                        userRole)
                };

                var claimsIdentity = new ClaimsIdentity(
                    claims,
                    CookieAuthenticationDefaults
                        .AuthenticationScheme);

                var authProperties =
                    new AuthenticationProperties
                    {
                        IsPersistent = RememberMe
                    };

                // 8. Sign user in

                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults
                        .AuthenticationScheme,

                    new ClaimsPrincipal(claimsIdentity),

                    authProperties);

                // 9. Redirect users to their role-specific dashboard

                return userRole switch
                {
                    "Client" => RedirectToPage("/Dashboard/ClientDashboard"),

                    "Admin" => RedirectToPage("/Dashboard/AdminDashboard"),

                    "Freelancer" => RedirectToPage("/Dashboard/FreelancerDashboard"),

                    "Manager" => RedirectToPage("/Dashboard/ManagerDashboard"),

                    _ => RedirectToPage("/Index")
                };
            }
            catch (SqliteException ex)
            {
                _logger.LogError(ex, "Login database error.");

                ModelState.AddModelError(
                    string.Empty,
                    "Unable to log in. Please try again.");

                return Page();
            }
        }
    }
}
