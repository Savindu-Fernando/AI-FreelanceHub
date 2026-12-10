using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Data.Sqlite;

namespace AI_FreelanceHub.Web.Pages.Dashboard
{
    [Authorize(Roles = "Admin")]
    public class AdminDashboardModel : PageModel
    {
        private readonly string _connectionString;
        private readonly ILogger<AdminDashboardModel> _logger;

        public AdminDashboardModel(
            IConfiguration configuration,
            ILogger<AdminDashboardModel> logger)
        {
            _connectionString = configuration
                .GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Database connection string not found.");

            _logger = logger;
        }

        // Dashboard statistics
        public long TotalUsers { get; private set; }

        public long PendingApprovals { get; private set; }

        public long PendingPayments { get; private set; }

        public long OpenComplaints { get; private set; }

        // Database error message
        public string? DatabaseError { get; private set; }

        public async Task OnGetAsync()
        {
            try
            {
                await using var connection =
                    new SqliteConnection(_connectionString);

                await connection.OpenAsync();

                // Enable foreign-key enforcement.
                await using (var foreignKeyCommand =
                    connection.CreateCommand())
                {
                    foreignKeyCommand.CommandText =
                        "PRAGMA foreign_keys = ON;";

                    await foreignKeyCommand.ExecuteNonQueryAsync();
                }

                // Retrieve dashboard statistics.
                await using var command =
                    connection.CreateCommand();

                command.CommandText = """
                    SELECT
                        (SELECT COUNT(*)
                         FROM UserAccount) AS TotalUsers,

                        (
                            (SELECT COUNT(*)
                             FROM Freelancer
                             WHERE AccountStatus = 'Pending')
                            +
                            (SELECT COUNT(*)
                             FROM Client
                             WHERE AccountStatus = 'Pending')
                        ) AS PendingApprovals,

                        (SELECT COUNT(*)
                         FROM Payment
                         WHERE PaymentStatus = 'Pending')
                         AS PendingPayments,

                        (SELECT COUNT(*)
                         FROM Complaint
                         WHERE ComplaintStatus = 'Open')
                         AS OpenComplaints;
                    """;

                await using var reader =
                    await command.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    TotalUsers = reader.GetInt64(0);
                    PendingApprovals = reader.GetInt64(1);
                    PendingPayments = reader.GetInt64(2);
                    OpenComplaints = reader.GetInt64(3);
                }
            }
            catch (SqliteException ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to load Admin Dashboard statistics.");

                DatabaseError =
                    "Unable to load dashboard statistics. Please try again.";
            }
        }
    }
}
