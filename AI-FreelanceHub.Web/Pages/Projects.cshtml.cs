
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Data.Sqlite;

namespace AI_FreelanceHub.Web.Pages
{
    [AllowAnonymous]
    public class ProjectsModel : PageModel
    {
        private readonly string _connectionString;
        private readonly ILogger<ProjectsModel> _logger;

        public ProjectsModel(
            IConfiguration configuration,
            ILogger<ProjectsModel> logger)
        {
            _connectionString = configuration
                .GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Database connection string not found.");

            _logger = logger;
        }

        // Represents an individual project
        public class ProjectItem
        {
            public int ProjectID { get; set; }

            public string Title { get; set; } = "";

            public string Description { get; set; } = "";

            public decimal Budget { get; set; }

            public string Deadline { get; set; } = "";

            public string ProjectStatus { get; set; } = "";

            public string OrganizationName { get; set; } = "";

            public int ProposalCount { get; set; }

            public string Skills { get; set; } = "";
        }

        public List<ProjectItem> Projects { get; set; } = new();

        public string? ErrorMessage { get; set; }

        public async Task OnGetAsync()
        {
            try
            {
                await using var connection =
                    new SqliteConnection(_connectionString);

                await connection.OpenAsync();

                using var command = connection.CreateCommand();

                command.CommandText = @"
                    SELECT
                        p.ProjectID,
                        p.Title,
                        COALESCE(p.Description, ''),
                        p.Budget,
                        p.Deadline,
                        p.ProjectStatus,
                        c.OrganizationName,

                        (
                            SELECT COUNT(*)
                            FROM Proposal pr
                            WHERE pr.ProjectID = p.ProjectID
                            AND pr.ProposalStatus != 'Withdrawn'
                        ) AS ProposalCount,

                        COALESCE(
                            (
                                SELECT GROUP_CONCAT(
                                    s.SkillName, ', ')
                                FROM ProjectRequirement r
                                JOIN AISkill s
                                    ON s.SkillID = r.SkillID
                                WHERE r.ProjectID = p.ProjectID
                            ), ''
                        ) AS Skills

                    FROM Project p

                    JOIN Client c
                        ON c.ClientID = p.ClientID

                    WHERE p.ProjectStatus = 'Open'
                    AND DATE(p.Deadline) >= DATE('now')

                    ORDER BY p.PostedDate DESC,
                             p.ProjectID DESC;";

                await using var reader =
                    await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    Projects.Add(new ProjectItem
                    {
                        ProjectID = reader.GetInt32(0),
                        Title = reader.GetString(1),
                        Description = reader.GetString(2),
                        Budget = reader.GetDecimal(3),
                        Deadline = reader.GetString(4),
                        ProjectStatus = reader.GetString(5),
                        OrganizationName = reader.GetString(6),
                        ProposalCount = reader.GetInt32(7),
                        Skills = reader.GetString(8)
                    });
                }
            }
            catch (SqliteException ex)
            {
                Projects.Clear();

                _logger.LogError(
                    ex, "Failed to retrieve projects.");

                ErrorMessage =
                    "Unable to load projects. Please try again.";
            }
        }
    }
}
