using AI_FreelanceHub.Web.Repositories;
using System.Security.Claims;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Data.Sqlite;

namespace AI_FreelanceHub.Web.Pages
{
    [AllowAnonymous]
    public class ProjectDetailsModel : PageModel
    {
        private readonly string _connectionString;
        private readonly ProposalRepository _proposalRepository;
        public ProposalOpportunity? ProposalOpportunity { get; private set; }
        private readonly ILogger<ProjectDetailsModel> _logger;

        public ProjectDetailsModel(
            IConfiguration configuration,
            ILogger<ProjectDetailsModel> logger, ProposalRepository proposalRepository)
        {
            _connectionString = configuration
                .GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Database connection string not found.");

            _logger = logger;
            _proposalRepository = proposalRepository;
        }

        public class ProjectInfo
        {
            public int ProjectID { get; set; }
            public string Title { get; set; } = "";
            public string Description { get; set; } = "";
            public decimal Budget { get; set; }
            public string PostedDate { get; set; } = "";
            public string Deadline { get; set; } = "";
            public string ProjectStatus { get; set; } = "";
            public string OrganizationName { get; set; } = "";
            public string Country { get; set; } = "";
            public int ProposalCount { get; set; }
        }

        public class SkillRequirement
        {
            public string SkillName { get; set; } = "";
            public string RequiredLevel { get; set; } = "";
            public string Notes { get; set; } = "";
        }

        public ProjectInfo Project { get; set; } = new();

        public List<SkillRequirement> Requirements { get; set; }
            = new();

        public string? ErrorMessage { get; set; }

        public async Task<IActionResult> OnGetAsync(int id)
        {
            // 1. Validate project ID

            if (id <= 0)
            {
                return NotFound();
            }

            try
            {
                // 2. Open database connection

                await using var connection =
                    new SqliteConnection(_connectionString);

                await connection.OpenAsync();

                // 3. Retrieve project details

                using var command = connection.CreateCommand();

                command.CommandText = @"
                    SELECT
                        p.ProjectID,
                        p.Title,
                        COALESCE(p.Description, ''),
                        p.Budget,
                        p.PostedDate,
                        p.Deadline,
                        p.ProjectStatus,
                        c.OrganizationName,
                        c.Country,

                        (
                            SELECT COUNT(*)
                            FROM Proposal pr
                            WHERE pr.ProjectID = p.ProjectID
                            AND pr.ProposalStatus != 'Withdrawn'
                        ) AS ProposalCount

                    FROM Project p

                    JOIN Client c
                        ON c.ClientID = p.ClientID

                    WHERE p.ProjectID = @ProjectID
                    AND p.ProjectStatus = 'Open'
                    AND DATE(p.Deadline) >= DATE('now');";

                command.Parameters.AddWithValue(
                    "@ProjectID", id);

                await using (var reader =
                    await command.ExecuteReaderAsync())
                {
                    if (!await reader.ReadAsync())
                    {
                        return NotFound();
                    }

                    Project = new ProjectInfo
                    {
                        ProjectID = reader.GetInt32(0),
                        Title = reader.GetString(1),
                        Description = reader.GetString(2),
                        Budget = reader.GetDecimal(3),
                        PostedDate = reader.GetString(4),
                        Deadline = reader.GetString(5),
                        ProjectStatus = reader.GetString(6),
                        OrganizationName = reader.GetString(7),
                        Country = reader.GetString(8),
                        ProposalCount = reader.GetInt32(9)
                    };
                }

                // 4. Retrieve required skills

                using var skillCommand =
                    connection.CreateCommand();

                skillCommand.CommandText = @"
                    SELECT
                        s.SkillName,
                        r.RequiredLevel,
                        COALESCE(r.Notes, '')

                    FROM ProjectRequirement r

                    JOIN AISkill s
                        ON s.SkillID = r.SkillID

                    WHERE r.ProjectID = @ProjectID

                    ORDER BY s.SkillName;";

                skillCommand.Parameters.AddWithValue(
                    "@ProjectID", id);

                await using var skillReader =
                    await skillCommand.ExecuteReaderAsync();

                while (await skillReader.ReadAsync())
                {
                    Requirements.Add(new SkillRequirement
                    {
                        SkillName = skillReader.GetString(0),
                        RequiredLevel = skillReader.GetString(1),
                        Notes = skillReader.GetString(2)
                    });
                }

                if (User.IsInRole("Freelancer") && int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int userId))
                    ProposalOpportunity = await _proposalRepository.GetOpportunityAsync(userId, id);
                return Page();
            }
            catch (SqliteException ex)
            {
                _logger.LogError(
                    ex, "Unable to load project {ProjectID}.", id);

                ErrorMessage =
                    "Unable to load project details. Please try again.";

                return Page();
            }
        }
    }
}
