using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.Sqlite;
using System.Security.Claims;

namespace AI_FreelanceHub.Web.Pages.Dashboard
{
    [Authorize(Roles = "Admin")]
    public class UserManagementModel : PageModel
    {
        private readonly string _connectionString;
        private readonly ILogger<UserManagementModel> _logger;

        public UserManagementModel(
            IConfiguration configuration,
            ILogger<UserManagementModel> logger)
        {
            _connectionString = configuration
                .GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Database connection string not found.");

            _logger = logger;
        }

        public List<ManagedUser> Users { get; private set; } = new();

        public string? DatabaseError { get; private set; }

        [BindProperty(SupportsGet = true)]
        public string? Search { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? UserType { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Status { get; set; }

        public long TotalUsers { get; private set; }
        public long TotalClients { get; private set; }
        public long TotalFreelancers { get; private set; }
        public long PendingApprovals { get; private set; }

        // Load user records and statistics.
        public async Task OnGetAsync()
        {
            try
            {
                await using var connection =
                    new SqliteConnection(_connectionString);

                await connection.OpenAsync();

                // Load independent dashboard statistics.
                await using (var statsCommand = connection.CreateCommand())
                {
                    statsCommand.CommandText = """
                        SELECT
                            (SELECT COUNT(*) FROM Client)
                            +
                            (SELECT COUNT(*) FROM Freelancer),

                            (SELECT COUNT(*) FROM Client),

                            (SELECT COUNT(*) FROM Freelancer),

                            (SELECT COUNT(*) FROM Client
                             WHERE AccountStatus = 'Pending')
                            +
                            (SELECT COUNT(*) FROM Freelancer
                             WHERE AccountStatus = 'Pending');
                        """;

                    await using var reader =
                        await statsCommand.ExecuteReaderAsync();

                    if (await reader.ReadAsync())
                    {
                        TotalUsers = reader.GetInt64(0);
                        TotalClients = reader.GetInt64(1);
                        TotalFreelancers = reader.GetInt64(2);
                        PendingApprovals = reader.GetInt64(3);
                    }
                }

                // Retrieve Client and Freelancer records.
                await using var command = connection.CreateCommand();

                command.CommandText = """
                    SELECT
                        u.UserID,
                        c.ClientID AS ProfileID,
                        'Client' AS UserType,
                        c.OrganizationName AS DisplayName,
                        c.ContactPerson,
                        u.Email,
                        c.Phone,
                        c.Country,
                        c.AccountStatus,
                        u.IsActive,
                        c.JoinDate
                    FROM Client c
                    INNER JOIN UserAccount u ON c.UserID = u.UserID

                    UNION ALL

                    SELECT
                        u.UserID,
                        f.FreelancerID AS ProfileID,
                        'Freelancer' AS UserType,
                        f.FirstName || ' ' || f.LastName AS DisplayName,
                        NULL AS ContactPerson,
                        u.Email,
                        f.Phone,
                        f.Country,
                        f.AccountStatus,
                        u.IsActive,
                        f.JoinDate
                    FROM Freelancer f
                    INNER JOIN UserAccount u ON f.UserID = u.UserID

                    ORDER BY JoinDate DESC;
                    """;

                await using var reader2 =
                    await command.ExecuteReaderAsync();

                while (await reader2.ReadAsync())
                {
                    var user = new ManagedUser
                    {
                        UserID = reader2.GetInt32(0),
                        ProfileID = reader2.GetInt32(1),
                        UserType = reader2.GetString(2),
                        DisplayName = reader2.GetString(3),
                        ContactPerson = reader2.IsDBNull(4)
                            ? null : reader2.GetString(4),
                        Email = reader2.GetString(5),
                        Phone = reader2.IsDBNull(6)
                            ? null : reader2.GetString(6),
                        Country = reader2.IsDBNull(7)
                            ? "" : reader2.GetString(7),
                        AccountStatus = reader2.GetString(8),
                        IsActive = reader2.GetInt32(9) == 1,
                        JoinDate = reader2.GetString(10)
                    };

                    // Search filter.
                    bool matchesSearch =
                        string.IsNullOrWhiteSpace(Search) ||
                        user.DisplayName.Contains(
                            Search, StringComparison.OrdinalIgnoreCase) ||
                        user.Email.Contains(
                            Search, StringComparison.OrdinalIgnoreCase) ||
                        (user.ContactPerson?.Contains(
                            Search, StringComparison.OrdinalIgnoreCase) ?? false);

                    // User type filter.
                    bool matchesType =
                        string.IsNullOrWhiteSpace(UserType) ||
                        user.UserType.Equals(
                            UserType, StringComparison.OrdinalIgnoreCase);

                    // Account status filter.
                    bool matchesStatus =
                        string.IsNullOrWhiteSpace(Status) ||
                        user.AccountStatus.Equals(
                            Status, StringComparison.OrdinalIgnoreCase);

                    if (matchesSearch && matchesType && matchesStatus)
                    {
                        Users.Add(user);
                    }
                }
            }
            catch (SqliteException ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to load User Management records.");

                DatabaseError =
                    "Unable to load user records. Please try again.";
            }
        }

        // Approve a pending Client or Freelancer account.
        public async Task<IActionResult> OnPostApproveAsync(
            int userId,
            string userType)
        {
            if (userType != "Client" && userType != "Freelancer")
            {
                return BadRequest();
            }

            try
            {
                await using var connection =
                    new SqliteConnection(_connectionString);

                await connection.OpenAsync();

                // Identify the currently authenticated Admin.
                var currentUserId = User.FindFirst(
                    ClaimTypes.NameIdentifier)?.Value;

                if (!int.TryParse(currentUserId, out int adminUserId))
                {
                    return Forbid();
                }

                await using var transaction =
                    await connection.BeginTransactionAsync();

                // Find the corresponding AdminID.
                await using var adminCommand =
                    connection.CreateCommand();

                adminCommand.Transaction =
                    (SqliteTransaction)transaction;

                adminCommand.CommandText = """
                    SELECT AdminID
                    FROM Admin
                    WHERE UserID = $userId
                      AND Status = 'Active';
                    """;

                adminCommand.Parameters.AddWithValue(
                    "$userId", adminUserId);

                var adminResult =
                    await adminCommand.ExecuteScalarAsync();

                if (adminResult == null)
                {
                    await transaction.RollbackAsync();
                    return Forbid();
                }

                int adminId = Convert.ToInt32(adminResult);

                // Update only the requested pending profile.
                string profileTable = userType == "Client"
                    ? "Client"
                    : "Freelancer";

                await using var profileCommand =
                    connection.CreateCommand();

                profileCommand.Transaction =
                    (SqliteTransaction)transaction;

                profileCommand.CommandText = $"""
                    UPDATE {profileTable}
                    SET AccountStatus = 'Active',
                        ApprovedByAdminID = $adminId
                    WHERE UserID = $targetUserId
                      AND AccountStatus = 'Pending';
                    """;

                profileCommand.Parameters.AddWithValue(
                    "$adminId", adminId);

                profileCommand.Parameters.AddWithValue(
                    "$targetUserId", userId);

                int rowsUpdated =
                    await profileCommand.ExecuteNonQueryAsync();

                if (rowsUpdated != 1)
                {
                    await transaction.RollbackAsync();

                    TempData["ErrorMessage"] =
                        "The account could not be approved. It may no longer be pending.";

                    return RedirectToPage(new
                    {
                        Search,
                        UserType,
                        Status
                    });
                }

                await transaction.CommitAsync();

                TempData["SuccessMessage"] =
                    "The user account has been approved successfully.";

                return RedirectToPage(new
                {
                    Search,
                    UserType,
                    Status
                });
            }
            catch (SqliteException ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to approve user account.");

                TempData["ErrorMessage"] =
                    "Unable to approve the account. Please try again.";

                return RedirectToPage(new
                {
                    Search,
                    UserType,
                    Status
                });
            }
        }

        // Suspend an active Client or Freelancer account.
        public async Task<IActionResult> OnPostSuspendAsync(
            int userId,
            string userType)
        {
            if (userType != "Client" && userType != "Freelancer")
            {
                return BadRequest();
            }

            try
            {
                await using var connection =
                    new SqliteConnection(_connectionString);

                await connection.OpenAsync();

                // Identify the currently authenticated Admin.
                var currentUserId = User.FindFirst(
                    ClaimTypes.NameIdentifier)?.Value;

                if (!int.TryParse(currentUserId, out int adminUserId))
                {
                    return Forbid();
                }

                await using var transaction =
                    await connection.BeginTransactionAsync();

                // Verify that the current user is an active Admin.
                await using var adminCommand =
                    connection.CreateCommand();

                adminCommand.Transaction =
                    (SqliteTransaction)transaction;

                adminCommand.CommandText = """
                    SELECT AdminID
                    FROM Admin
                    WHERE UserID = $userId
                      AND Status = 'Active';
                    """;

                adminCommand.Parameters.AddWithValue(
                    "$userId", adminUserId);

                var adminResult =
                    await adminCommand.ExecuteScalarAsync();

                if (adminResult == null)
                {
                    await transaction.RollbackAsync();
                    return Forbid();
                }

                // Select the permitted profile table.
                string profileTable = userType == "Client"
                    ? "Client"
                    : "Freelancer";

                // Update the Client or Freelancer profile.
                await using var profileCommand =
                    connection.CreateCommand();

                profileCommand.Transaction =
                    (SqliteTransaction)transaction;

                profileCommand.CommandText = $"""
                    UPDATE {profileTable}
                    SET AccountStatus = 'Suspended'
                    WHERE UserID = $targetUserId
                      AND AccountStatus = 'Active';
                    """;

                profileCommand.Parameters.AddWithValue(
                    "$targetUserId", userId);

                int profileRowsUpdated =
                    await profileCommand.ExecuteNonQueryAsync();

                if (profileRowsUpdated != 1)
                {
                    await transaction.RollbackAsync();

                    TempData["ErrorMessage"] =
                        "The account could not be suspended. It may no longer be active.";

                    return RedirectToPage(new
                    {
                        Search,
                        UserType,
                        Status
                    });
                }

                // Disable the corresponding login account.
                await using var accountCommand =
                    connection.CreateCommand();

                accountCommand.Transaction =
                    (SqliteTransaction)transaction;

                accountCommand.CommandText = """
                    UPDATE UserAccount
                    SET IsActive = 0
                    WHERE UserID = $targetUserId;
                    """;

                accountCommand.Parameters.AddWithValue(
                    "$targetUserId", userId);

                int accountRowsUpdated =
                    await accountCommand.ExecuteNonQueryAsync();

                if (accountRowsUpdated != 1)
                {
                    await transaction.RollbackAsync();

                    TempData["ErrorMessage"] =
                        "The account could not be suspended. Please try again.";

                    return RedirectToPage(new
                    {
                        Search,
                        UserType,
                        Status
                    });
                }

                // Save both updates together.
                await transaction.CommitAsync();

                TempData["SuccessMessage"] =
                    "The user account has been suspended successfully.";

                return RedirectToPage(new
                {
                    Search,
                    UserType,
                    Status
                });
            }
            catch (SqliteException ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to suspend user account.");

                TempData["ErrorMessage"] =
                    "Unable to suspend the account. Please try again.";

                return RedirectToPage(new
                {
                    Search,
                    UserType,
                    Status
                });
            }
        }

        // Reactivate a suspended Client or Freelancer account.
        public async Task<IActionResult> OnPostReactivateAsync(
            int userId,
            string userType)
        {
            if (userType != "Client" && userType != "Freelancer")
            {
                return BadRequest();
            }

            try
            {
                await using var connection =
                    new SqliteConnection(_connectionString);

                await connection.OpenAsync();

                // Identify the currently authenticated Admin.
                var currentUserId = User.FindFirst(
                    ClaimTypes.NameIdentifier)?.Value;

                if (!int.TryParse(currentUserId, out int adminUserId))
                {
                    return Forbid();
                }

                await using var transaction =
                    await connection.BeginTransactionAsync();

                // Verify that the current user is an active Admin.
                await using var adminCommand =
                    connection.CreateCommand();

                adminCommand.Transaction =
                    (SqliteTransaction)transaction;

                adminCommand.CommandText = """
                    SELECT AdminID
                    FROM Admin
                    WHERE UserID = $userId
                      AND Status = 'Active';
                    """;

                adminCommand.Parameters.AddWithValue(
                    "$userId", adminUserId);

                var adminResult =
                    await adminCommand.ExecuteScalarAsync();

                if (adminResult == null)
                {
                    await transaction.RollbackAsync();
                    return Forbid();
                }

                // Select the permitted profile table.
                string profileTable = userType == "Client"
                    ? "Client"
                    : "Freelancer";

                // Change the profile status from Suspended to Active.
                await using var profileCommand =
                    connection.CreateCommand();

                profileCommand.Transaction =
                    (SqliteTransaction)transaction;

                profileCommand.CommandText = $"""
                    UPDATE {profileTable}
                    SET AccountStatus = 'Active'
                    WHERE UserID = $targetUserId
                      AND AccountStatus = 'Suspended';
                    """;

                profileCommand.Parameters.AddWithValue(
                    "$targetUserId", userId);

                int profileRowsUpdated =
                    await profileCommand.ExecuteNonQueryAsync();

                if (profileRowsUpdated != 1)
                {
                    await transaction.RollbackAsync();

                    TempData["ErrorMessage"] =
                        "The account could not be reactivated. It may no longer be suspended.";

                    return RedirectToPage(new
                    {
                        Search,
                        UserType,
                        Status
                    });
                }

                // Re-enable the corresponding login account.
                await using var accountCommand =
                    connection.CreateCommand();

                accountCommand.Transaction =
                    (SqliteTransaction)transaction;

                accountCommand.CommandText = """
                    UPDATE UserAccount
                    SET IsActive = 1
                    WHERE UserID = $targetUserId;
                    """;

                accountCommand.Parameters.AddWithValue(
                    "$targetUserId", userId);

                int accountRowsUpdated =
                    await accountCommand.ExecuteNonQueryAsync();

                if (accountRowsUpdated != 1)
                {
                    await transaction.RollbackAsync();

                    TempData["ErrorMessage"] =
                        "The account could not be reactivated. Please try again.";

                    return RedirectToPage(new
                    {
                        Search,
                        UserType,
                        Status
                    });
                }

                // Save both updates together.
                await transaction.CommitAsync();

                TempData["SuccessMessage"] =
                    "The user account has been reactivated successfully.";

                return RedirectToPage(new
                {
                    Search,
                    UserType,
                    Status
                });
            }
            catch (SqliteException ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to reactivate user account.");

                TempData["ErrorMessage"] =
                    "Unable to reactivate the account. Please try again.";

                return RedirectToPage(new
                {
                    Search,
                    UserType,
                    Status
                });
            }
        }

        // User information displayed in the management table.
        public class ManagedUser
        {
            public int UserID { get; set; }
            public int ProfileID { get; set; }
            public string UserType { get; set; } = "";
            public string DisplayName { get; set; } = "";
            public string? ContactPerson { get; set; }
            public string Email { get; set; } = "";
            public string? Phone { get; set; }
            public string Country { get; set; } = "";
            public string AccountStatus { get; set; } = "";
            public bool IsActive { get; set; }
            public string JoinDate { get; set; } = "";
        }
    }
}
