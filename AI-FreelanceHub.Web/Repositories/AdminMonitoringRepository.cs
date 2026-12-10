using Microsoft.Data.Sqlite;

namespace AI_FreelanceHub.Web.Repositories
{
    public class AdminMonitoringRepository
    {
        private readonly string _connectionString;

        public AdminMonitoringRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Database connection string not found.");
        }

        // Retrieve all projects for Admin monitoring.
        public async Task<List<AdminProjectItem>> GetProjectsAsync()
        {
            var projects = new List<AdminProjectItem>();

            using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT
                    p.ProjectID,
                    p.Title,
                    COALESCE(c.OrganizationName, 'Unknown Client'),
                    p.Budget,
                    p.PostedDate,
                    p.Deadline,
                    p.ProjectStatus,

                    (
                        SELECT COUNT(*)
                        FROM Proposal pr
                        WHERE pr.ProjectID = p.ProjectID
                          AND pr.ProposalStatus != 'Withdrawn'
                    ) AS ProposalCount

                FROM Project p

                LEFT JOIN Client c
                    ON p.ClientID = c.ClientID

                ORDER BY p.PostedDate DESC, p.ProjectID DESC;
            ";

            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                projects.Add(new AdminProjectItem
                {
                    ProjectID = reader.GetInt32(0),
                    Title = reader.GetString(1),
                    OrganizationName = reader.GetString(2),
                    Budget = Convert.ToDecimal(reader.GetValue(3)),
                    PostedDate = reader.GetString(4),
                    Deadline = reader.GetString(5),
                    ProjectStatus = reader.GetString(6),
                    ProposalCount = reader.GetInt32(7)
                });
            }

            return projects;
        }

        // Retrieve all proposals for Admin monitoring.
        public async Task<List<AdminProposalItem>> GetProposalsAsync()
        {
            var proposals = new List<AdminProposalItem>();

            using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT
                    pr.ProposalID,
                    p.Title,
                    COALESCE(f.FirstName || ' ' || f.LastName, 'Unknown Freelancer'),
                    COALESCE(u.Email, ''),
                    COALESCE(c.OrganizationName, 'Unknown Client'),
                    pr.BidAmount,
                    pr.EstimatedDays,
                    pr.SubmittedDate,
                    pr.ProposalStatus,
                    p.ProjectStatus

                FROM Proposal pr

                INNER JOIN Project p
                    ON pr.ProjectID = p.ProjectID

                LEFT JOIN Client c
                    ON p.ClientID = c.ClientID

                LEFT JOIN Freelancer f
                    ON pr.FreelancerID = f.FreelancerID

                LEFT JOIN UserAccount u
                    ON f.UserID = u.UserID

                ORDER BY pr.SubmittedDate DESC, pr.ProposalID DESC;
            ";

            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                proposals.Add(new AdminProposalItem
                {
                    ProposalID = reader.GetInt32(0),
                    ProjectTitle = reader.GetString(1),
                    FreelancerName = reader.GetString(2),
                    FreelancerEmail = reader.GetString(3),
                    OrganizationName = reader.GetString(4),
                    BidAmount = Convert.ToDecimal(reader.GetValue(5)),
                    EstimatedDays = reader.GetInt32(6),
                    SubmittedDate = reader.GetString(7),
                    ProposalStatus = reader.GetString(8),
                    ProjectStatus = reader.GetString(9)
                });
            }

            return proposals;
        }
    }

    // Represents a project displayed in Admin monitoring.
    public class AdminProjectItem
    {
        public int ProjectID { get; set; }

        public string Title { get; set; } = string.Empty;

        public string OrganizationName { get; set; } = string.Empty;

        public decimal Budget { get; set; }

        public string PostedDate { get; set; } = string.Empty;

        public string Deadline { get; set; } = string.Empty;

        public string ProjectStatus { get; set; } = string.Empty;

        public int ProposalCount { get; set; }
    }

    // Represents a proposal displayed in Admin monitoring.
    public class AdminProposalItem
    {
        public int ProposalID { get; set; }

        public string ProjectTitle { get; set; } = string.Empty;

        public string FreelancerName { get; set; } = string.Empty;

        public string FreelancerEmail { get; set; } = string.Empty;

        public string OrganizationName { get; set; } = string.Empty;

        public decimal BidAmount { get; set; }

        public int EstimatedDays { get; set; }

        public string SubmittedDate { get; set; } = string.Empty;

        public string ProposalStatus { get; set; } = string.Empty;

        public string ProjectStatus { get; set; } = string.Empty;
    }
}
