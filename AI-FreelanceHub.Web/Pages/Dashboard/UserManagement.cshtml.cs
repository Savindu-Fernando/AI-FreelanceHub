
using Microsoft.AspNetCore.Authorization;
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

        public async Task OnGetAsync()
        {
            try
            {
                await using var connection =
                    new SqliteConnection(_connectionString);

                await connection.OpenAsync();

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

                await using var reader =
                    await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    Users.Add(new ManagedUser
                    {
                        UserID = reader.GetInt32(0),
                        ProfileID = reader.GetInt32(1),
                        UserType = reader.GetString(2),
                        DisplayName = reader.GetString(3),
                        ContactPerson = reader.IsDBNull(4)
                            ? null : reader.GetString(4),
                        Email = reader.GetString(5),
                        Phone = reader.IsDBNull(6)
                            ? null : reader.GetString(6),
                        Country = reader.GetString(7),
                        AccountStatus = reader.GetString(8),
                        IsActive = reader.GetInt32(9) == 1,
                        JoinDate = reader.GetString(10)
                    });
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
