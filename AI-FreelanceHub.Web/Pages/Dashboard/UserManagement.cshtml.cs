using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.Sqlite;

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

        public async Task OnGetAsync()
        {
            try
            {
                await using var connection =
                    new SqliteConnection(_connectionString);

                await connection.OpenAsync();

                // Load independent statistics.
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

                // Load filtered user records.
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

                    // Apply search.
                    bool matchesSearch =
                        string.IsNullOrWhiteSpace(Search) ||
                        user.DisplayName.Contains(
                            Search, StringComparison.OrdinalIgnoreCase) ||
                        user.Email.Contains(
                            Search, StringComparison.OrdinalIgnoreCase) ||
                        (user.ContactPerson?.Contains(
                            Search, StringComparison.OrdinalIgnoreCase) ?? false);

                    // Apply user type filter.
                    bool matchesType =
                        string.IsNullOrWhiteSpace(UserType) ||
                        user.UserType.Equals(
                            UserType, StringComparison.OrdinalIgnoreCase);

                    // Apply account status filter.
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
