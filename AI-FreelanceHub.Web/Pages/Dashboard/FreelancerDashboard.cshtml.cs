using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.Sqlite;
using System.Security.Claims;

namespace AI_FreelanceHub.Web.Pages.Dashboard
{
    [Authorize(Roles = "Freelancer")]
    public class FreelancerDashboardModel : PageModel
    {
        private readonly string _connectionString;
        private readonly ILogger<FreelancerDashboardModel> _logger;

        public FreelancerDashboardModel(
            IConfiguration configuration,
            ILogger<FreelancerDashboardModel> logger)
        {
            _connectionString = configuration
                .GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Database connection string not found.");

            _logger = logger;
        }

        public FreelancerSummary Summary { get; set; } = new();

        public string? ErrorMessage { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            if (!int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int userId))
            {
                return Challenge();
            }

            try
            {
                using var connection =
                    new SqliteConnection(_connectionString);

                await connection.OpenAsync();

                using var command = connection.CreateCommand();

                command.CommandText = @"
                    SELECT
                        s.FreelancerID,
                        s.FirstName,
                        s.LastName,
                        s.AccountStatus,
                        s.HourlyRate,
                        s.TotalProposals,
                        s.PendingProposals,
                        s.AcceptedProposals,
                        s.ActiveAssignments,
                        s.CompletedProjects,
                        s.TotalSkills,
                        s.IsProfileComplete,
                        (SELECT AVG(v.Rating)
                         FROM vw_FreelancerClientReviews v
                         WHERE v.FreelancerID = s.FreelancerID),
                        (SELECT COUNT(*)
                         FROM vw_FreelancerClientReviews v
                         WHERE v.FreelancerID = s.FreelancerID)

                    FROM vw_FreelancerDashboardSummary s

                    JOIN UserAccount u
                        ON s.UserID = u.UserID

                    WHERE s.UserID = @UserID
                      AND u.IsActive = 1
                      AND u.UserRole = 'Freelancer';
                ";

                command.Parameters.AddWithValue(
                    "@UserID", userId);

                using var reader =
                    await command.ExecuteReaderAsync();

                if (!await reader.ReadAsync())
                    return Forbid();

                Summary = new FreelancerSummary
                {
                    FreelancerID = reader.GetInt32(0),
                    FirstName = reader.GetString(1),
                    LastName = reader.GetString(2),
                    AccountStatus = reader.GetString(3),
                    HourlyRate = reader.GetDecimal(4),
                    TotalProposals = reader.GetInt32(5),
                    PendingProposals = reader.GetInt32(6),
                    AcceptedProposals = reader.GetInt32(7),
                    ActiveAssignments = reader.GetInt32(8),
                    CompletedProjects = reader.GetInt32(9),
                    TotalSkills = reader.GetInt32(10),
                    IsProfileComplete = reader.GetInt32(11) == 1,
                    AverageRating = reader.IsDBNull(12) ? null : reader.GetDouble(12),
                    ReviewCount = reader.GetInt32(13)
                };

                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex, "Failed to load freelancer dashboard.");

                ErrorMessage =
                    "Unable to load your dashboard. Please try again.";

                return Page();
            }
        }
    }

    public class FreelancerSummary
    {
        public int FreelancerID { get; set; }

        public string FirstName { get; set; } = string.Empty;

        public string LastName { get; set; } = string.Empty;

        public string AccountStatus { get; set; } = string.Empty;

        public decimal HourlyRate { get; set; }

        public int TotalProposals { get; set; }

        public int PendingProposals { get; set; }

        public int AcceptedProposals { get; set; }

        public int ActiveAssignments { get; set; }

        public int CompletedProjects { get; set; }

        public int TotalSkills { get; set; }

        public bool IsProfileComplete { get; set; }

        public double? AverageRating { get; set; }

        public int ReviewCount { get; set; }
    }
}
