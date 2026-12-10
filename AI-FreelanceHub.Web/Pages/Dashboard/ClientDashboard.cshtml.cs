using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.Sqlite;
using System.Security.Claims;

namespace AI_FreelanceHub.Web.Pages.Dashboard
{
    [Authorize(Roles = "Client")]
    public class ClientDashboardModel : PageModel
    {
        private readonly string _connectionString;
        private readonly ILogger<ClientDashboardModel> _logger;

        public ClientDashboardModel(
            IConfiguration configuration,
            ILogger<ClientDashboardModel> logger)
        {
            _connectionString = configuration
                .GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Database connection string not found.");

            _logger = logger;
        }

        public ClientSummary Summary { get; set; } = new();

        public List<RecentProject> RecentProjects { get; set; } = new();

        public string? ErrorMessage { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            // Retrieve the authenticated user's ID.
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

                // Retrieve dashboard statistics using SQL View.
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = @"
                        SELECT
                            ClientID,
                            OrganizationName,
                            ContactPerson,
                            AccountStatus,
                            TotalProjects,
                            OpenProjects,
                            AssignedProjects,
                            InProgressProjects,
                            CompletedProjects,
                            CancelledProjects,
                            TotalBudget
                        FROM vw_ClientProjectSummary
                        WHERE UserID = @UserID;
                    ";

                    command.Parameters.AddWithValue(
                        "@UserID", userId);

                    using var reader =
                        await command.ExecuteReaderAsync();

                    if (!await reader.ReadAsync())
                    {
                        return Forbid();
                    }

                    Summary = new ClientSummary
                    {
                        ClientID = reader.GetInt32(0),
                        OrganizationName = reader.GetString(1),
                        ContactPerson = reader.GetString(2),
                        AccountStatus = reader.GetString(3),
                        TotalProjects = reader.GetInt32(4),
                        OpenProjects = reader.GetInt32(5),
                        AssignedProjects = reader.GetInt32(6),
                        InProgressProjects = reader.GetInt32(7),
                        CompletedProjects = reader.GetInt32(8),
                        CancelledProjects = reader.GetInt32(9),
                        TotalBudget = reader.GetDecimal(10)
                    };
                }

                // Retrieve the client's five most recent projects.
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = @"
                        SELECT
                            p.ProjectID,
                            p.Title,
                            p.Budget,
                            p.Deadline,
                            p.ProjectStatus,
                            (
                                SELECT COUNT(*)
                                FROM Proposal pr
                                WHERE pr.ProjectID = p.ProjectID
                                AND pr.ProposalStatus != 'Withdrawn'
                            ) AS ProposalCount
                        FROM Project p
                        WHERE p.ClientID = @ClientID
                        ORDER BY p.PostedDate DESC,
                                 p.ProjectID DESC
                        LIMIT 5;
                    ";

                    command.Parameters.AddWithValue(
                        "@ClientID", Summary.ClientID);

                    using var reader =
                        await command.ExecuteReaderAsync();

                    while (await reader.ReadAsync())
                    {
                        RecentProjects.Add(new RecentProject
                        {
                            ProjectID = reader.GetInt32(0),
                            Title = reader.GetString(1),
                            Budget = reader.GetDecimal(2),
                            Deadline = reader.GetString(3),
                            ProjectStatus = reader.GetString(4),
                            ProposalCount = reader.GetInt32(5)
                        });
                    }
                }

                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex, "Failed to load client dashboard.");

                ErrorMessage =
                    "Unable to load dashboard information.";

                return Page();
            }
        }

        public class ClientSummary
        {
            public int ClientID { get; set; }

            public string OrganizationName { get; set; }
                = string.Empty;

            public string ContactPerson { get; set; }
                = string.Empty;

            public string AccountStatus { get; set; }
                = string.Empty;

            public int TotalProjects { get; set; }

            public int OpenProjects { get; set; }

            public int AssignedProjects { get; set; }

            public int InProgressProjects { get; set; }

            public int CompletedProjects { get; set; }

            public int CancelledProjects { get; set; }

            public decimal TotalBudget { get; set; }
        }

        public class RecentProject
        {
            public int ProjectID { get; set; }

            public string Title { get; set; } = string.Empty;

            public decimal Budget { get; set; }

            public string Deadline { get; set; } = string.Empty;

            public string ProjectStatus { get; set; }
                = string.Empty;

            public int ProposalCount { get; set; }
        }
    }
}
