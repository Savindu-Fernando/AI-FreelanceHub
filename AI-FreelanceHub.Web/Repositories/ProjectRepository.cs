using Microsoft.Data.Sqlite;
using System.Globalization;

namespace AI_FreelanceHub.Web.Repositories
{
    public class ProjectRepository
    {
        private readonly string _connectionString;

        public ProjectRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Database connection string not found.");
        }

        // Retrieve all available AI skills.
        public async Task<List<SkillOption>> GetSkillsAsync()
        {
            var skills = new List<SkillOption>();

            using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT SkillID, SkillName
                FROM AISkill
                ORDER BY SkillName;
            ";

            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                skills.Add(new SkillOption
                {
                    SkillID = reader.GetInt32(0),
                    SkillName = reader.GetString(1)
                });
            }

            return skills;
        }

        // Retrieve the ClientID of an active client account.
        public async Task<int?> GetActiveClientIdAsync(int userId)
        {
            using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT c.ClientID
                FROM Client c
                INNER JOIN UserAccount u
                    ON c.UserID = u.UserID
                WHERE u.UserID = @UserID
                  AND u.UserRole = 'Client'
                  AND u.IsActive = 1
                  AND c.AccountStatus = 'Active';
            ";

            command.Parameters.AddWithValue("@UserID", userId);

            var result = await command.ExecuteScalarAsync();

            return result == null || result == DBNull.Value
                ? null
                : Convert.ToInt32(result);
        }

        // Stored Procedure Equivalent 01:
        // Create a project and its skill requirements.
        public async Task<int> CreateProjectAsync(
            int userId,
            string title,
            string description,
            decimal budget,
            DateTime deadline,
            List<ProjectSkillInput> requirements)
        {
            if (string.IsNullOrWhiteSpace(title))
                throw new ArgumentException("Project title is required.");

            if (string.IsNullOrWhiteSpace(description))
                throw new ArgumentException("Project description is required.");

            if (budget <= 0)
                throw new ArgumentException("Budget must be greater than zero.");

            if (deadline.Date <= DateTime.Today)
                throw new ArgumentException("Deadline must be a future date.");

            if (requirements == null || requirements.Count == 0)
                throw new ArgumentException("Select at least one required skill.");

            if (requirements.Any(r => r.SkillID <= 0))
                throw new ArgumentException("Select a valid AI skill.");

            if (requirements.Select(r => r.SkillID).Distinct().Count()
                != requirements.Count)
            {
                throw new ArgumentException(
                    "Duplicate skills are not allowed.");
            }

            string[] validLevels =
            {
                "Beginner",
                "Intermediate",
                "Advanced",
                "Expert"
            };

            if (requirements.Any(r => !validLevels.Contains(r.RequiredLevel)))
                throw new ArgumentException("Invalid proficiency level.");

            using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            using var transaction = connection.BeginTransaction();

            try
            {
                int clientId;
                int projectId;

                // Step 1: Verify client permissions.
                using (var command = connection.CreateCommand())
                {
                    command.Transaction = transaction;

                    command.CommandText = @"
                        SELECT c.ClientID
                        FROM Client c
                        INNER JOIN UserAccount u
                            ON c.UserID = u.UserID
                        WHERE u.UserID = @UserID
                          AND u.UserRole = 'Client'
                          AND u.IsActive = 1
                          AND c.AccountStatus = 'Active';
                    ";

                    command.Parameters.AddWithValue("@UserID", userId);

                    var result = await command.ExecuteScalarAsync();

                    if (result == null || result == DBNull.Value)
                    {
                        throw new UnauthorizedAccessException(
                            "Only active clients can publish projects.");
                    }

                    clientId = Convert.ToInt32(result);
                }

                // Step 2: Insert the project.
                using (var command = connection.CreateCommand())
                {
                    command.Transaction = transaction;

                    command.CommandText = @"
                        INSERT INTO Project
                        (
                            ClientID,
                            Title,
                            Description,
                            Budget,
                            Deadline,
                            ProjectStatus
                        )
                        VALUES
                        (
                            @ClientID,
                            @Title,
                            @Description,
                            @Budget,
                            @Deadline,
                            'Open'
                        )
                        RETURNING ProjectID;
                    ";

                    command.Parameters.AddWithValue("@ClientID", clientId);
                    command.Parameters.AddWithValue("@Title", title.Trim());
                    command.Parameters.AddWithValue(
                        "@Description", description.Trim());
                    command.Parameters.AddWithValue("@Budget", budget);
                    command.Parameters.AddWithValue(
                        "@Deadline",
                        deadline.ToString("yyyy-MM-dd",
                            CultureInfo.InvariantCulture));

                    projectId = Convert.ToInt32(
                        await command.ExecuteScalarAsync());
                }

                // Step 3: Insert each required skill.
                foreach (var requirement in requirements)
                {
                    using var command = connection.CreateCommand();

                    command.Transaction = transaction;

                    command.CommandText = @"
                        INSERT INTO ProjectRequirement
                        (
                            ProjectID,
                            SkillID,
                            RequiredLevel,
                            Notes
                        )
                        VALUES
                        (
                            @ProjectID,
                            @SkillID,
                            @RequiredLevel,
                            @Notes
                        );
                    ";

                    command.Parameters.AddWithValue(
                        "@ProjectID", projectId);

                    command.Parameters.AddWithValue(
                        "@SkillID", requirement.SkillID);

                    command.Parameters.AddWithValue(
                        "@RequiredLevel", requirement.RequiredLevel);

                    command.Parameters.AddWithValue(
                        "@Notes",
                        string.IsNullOrWhiteSpace(requirement.Notes)
                            ? (object)DBNull.Value
                            : requirement.Notes.Trim());

                    await command.ExecuteNonQueryAsync();
                }

                // Step 4: Save all changes.
                transaction.Commit();

                return projectId;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        // Retrieve all projects belonging to the authenticated client.
        public async Task<List<ClientProjectItem>> GetClientProjectsAsync(
            int userId)
        {
            var projects = new List<ClientProjectItem>();

            using var connection = new SqliteConnection(_connectionString);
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
             p.PostedDate,

             (
                 SELECT COUNT(*)
                 FROM Proposal pr
                 WHERE pr.ProjectID = p.ProjectID
                 AND pr.ProposalStatus != 'Withdrawn'
             ) AS ProposalCount,

             COALESCE(
                 (
                     SELECT GROUP_CONCAT(s.SkillName, ', ')
                     FROM ProjectRequirement r
                     JOIN AISkill s
                         ON r.SkillID = s.SkillID
                     WHERE r.ProjectID = p.ProjectID
                 ), ''
             ) AS Skills

         FROM Project p

         INNER JOIN Client c
             ON p.ClientID = c.ClientID

         INNER JOIN UserAccount u
             ON c.UserID = u.UserID

         WHERE c.UserID = @UserID
           AND u.UserRole = 'Client'
           AND u.IsActive = 1

         ORDER BY p.PostedDate DESC,
                  p.ProjectID DESC;
     ";

            command.Parameters.AddWithValue("@UserID", userId);

            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                projects.Add(new ClientProjectItem
                {
                    ProjectID = reader.GetInt32(0),
                    Title = reader.GetString(1),
                    Description = reader.GetString(2),
                    Budget = reader.GetDecimal(3),
                    Deadline = reader.GetString(4),
                    ProjectStatus = reader.GetString(5),
                    PostedDate = reader.GetString(6),
                    ProposalCount = reader.GetInt32(7),
                    Skills = reader.GetString(8)
                });
            }

            return projects;
        }

        public async Task<EditableProject?> GetProjectForEditAsync(
            int userId, int projectId)
        {
            using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            EditableProject project;

            using (var command = connection.CreateCommand())
            {
                command.CommandText = @"
            SELECT
                p.ProjectID,
                p.Title,
                COALESCE(p.Description, ''),
                p.Budget,
                p.Deadline

            FROM Project p

            JOIN Client c ON p.ClientID = c.ClientID
            JOIN UserAccount u ON c.UserID = u.UserID

            WHERE p.ProjectID = @ProjectID
              AND c.UserID = @UserID
              AND u.UserRole = 'Client'
              AND u.IsActive = 1
              AND c.AccountStatus = 'Active'
              AND p.ProjectStatus = 'Open'

              AND NOT EXISTS (
                  SELECT 1
                  FROM Proposal pr
                  WHERE pr.ProjectID = p.ProjectID
              );
        ";

                command.Parameters.AddWithValue("@ProjectID", projectId);
                command.Parameters.AddWithValue("@UserID", userId);

                using var reader = await command.ExecuteReaderAsync();

                if (!await reader.ReadAsync())
                    return null;

                project = new EditableProject
                {
                    ProjectID = reader.GetInt32(0),
                    Title = reader.GetString(1),
                    Description = reader.GetString(2),
                    Budget = reader.GetDecimal(3),
                    Deadline = DateTime.Parse(
                        reader.GetString(4),
                        CultureInfo.InvariantCulture)
                };
            }

            // Retrieve existing skill requirements.
            using (var command = connection.CreateCommand())
            {
                command.CommandText = @"
            SELECT SkillID, RequiredLevel,
                   COALESCE(Notes, '')
            FROM ProjectRequirement
            WHERE ProjectID = @ProjectID
            ORDER BY SkillID;
        ";

                command.Parameters.AddWithValue("@ProjectID", projectId);

                using var reader = await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    project.Requirements.Add(new ProjectSkillInput
                    {
                        SkillID = reader.GetInt32(0),
                        RequiredLevel = reader.GetString(1),
                        Notes = reader.GetString(2)
                    });
                }
            }

            return project;
        }

        // Stored Procedure Equivalent 02:
        // Update an existing project and its skill requirements.
        public async Task<bool> UpdateProjectAsync(
            int userId,
            int projectId,
            string title,
            string description,
            decimal budget,
            DateTime deadline,
            List<ProjectSkillInput> requirements)
        {
            // Validate project information.
            if (string.IsNullOrWhiteSpace(title))
                throw new ArgumentException("Project title is required.");

            if (title.Trim().Length > 150)
                throw new ArgumentException("Project title is too long.");

            if (string.IsNullOrWhiteSpace(description))
                throw new ArgumentException("Project description is required.");

            if (budget <= 0)
                throw new ArgumentException("Budget must be greater than zero.");

            if (deadline.Date <= DateTime.Today)
                throw new ArgumentException("Select a future deadline.");

            if (requirements == null || requirements.Count == 0)
                throw new ArgumentException(
                    "Select at least one required skill.");

            if (requirements.Any(r => r.SkillID <= 0))
                throw new ArgumentException("Select valid AI skills.");

            if (requirements.Select(r => r.SkillID)
                .Distinct().Count() != requirements.Count)
            {
                throw new ArgumentException(
                    "Duplicate skills are not allowed.");
            }

            string[] validLevels =
            {
        "Beginner",
        "Intermediate",
        "Advanced",
        "Expert"
    };

            if (requirements.Any(r =>
                !validLevels.Contains(r.RequiredLevel)))
            {
                throw new ArgumentException(
                    "Invalid proficiency level.");
            }

            using var connection = new SqliteConnection(_connectionString);
            await connection.OpenAsync();

            using var transaction = connection.BeginTransaction();

            // Step 1: Update project information.
            using (var command = connection.CreateCommand())
            {
                command.Transaction = transaction;

                command.CommandText = @"
            UPDATE Project

            SET Title = @Title,
                Description = @Description,
                Budget = @Budget,
                Deadline = @Deadline

            WHERE ProjectID = @ProjectID
              AND ProjectStatus = 'Open'

              AND ClientID IN (
                  SELECT c.ClientID
                  FROM Client c
                  JOIN UserAccount u
                      ON c.UserID = u.UserID
                  WHERE c.UserID = @UserID
                    AND c.AccountStatus = 'Active'
                    AND u.UserRole = 'Client'
                    AND u.IsActive = 1
              )

              AND NOT EXISTS (
                  SELECT 1
                  FROM Proposal pr
                  WHERE pr.ProjectID = Project.ProjectID
              );
        ";

                command.Parameters.AddWithValue("@ProjectID", projectId);
                command.Parameters.AddWithValue("@UserID", userId);
                command.Parameters.AddWithValue("@Title", title.Trim());

                command.Parameters.AddWithValue(
                    "@Description", description.Trim());

                command.Parameters.AddWithValue("@Budget", budget);

                command.Parameters.AddWithValue(
                    "@Deadline",
                    deadline.ToString(
                        "yyyy-MM-dd",
                        CultureInfo.InvariantCulture));

                int affectedRows = await command.ExecuteNonQueryAsync();

                if (affectedRows == 0)
                {
                    transaction.Rollback();
                    return false;
                }
            }

            // Step 2: Remove existing skill requirements.
            using (var command = connection.CreateCommand())
            {
                command.Transaction = transaction;

                command.CommandText = @"
            DELETE FROM ProjectRequirement
            WHERE ProjectID = @ProjectID;
        ";

                command.Parameters.AddWithValue("@ProjectID", projectId);

                await command.ExecuteNonQueryAsync();
            }

            // Step 3: Insert updated skill requirements.
            foreach (var requirement in requirements)
            {
                using var command = connection.CreateCommand();

                command.Transaction = transaction;

                command.CommandText = @"
            INSERT INTO ProjectRequirement
            (
                ProjectID,
                SkillID,
                RequiredLevel,
                Notes
            )
            VALUES
            (
                @ProjectID,
                @SkillID,
                @RequiredLevel,
                @Notes
            );
        ";

                command.Parameters.AddWithValue(
                    "@ProjectID", projectId);

                command.Parameters.AddWithValue(
                    "@SkillID", requirement.SkillID);

                command.Parameters.AddWithValue(
                    "@RequiredLevel", requirement.RequiredLevel);

                command.Parameters.AddWithValue(
                    "@Notes",
                    string.IsNullOrWhiteSpace(requirement.Notes)
                        ? (object)DBNull.Value
                        : requirement.Notes.Trim());

                await command.ExecuteNonQueryAsync();
            }

            // Step 4: Save all changes.
            transaction.Commit();

            return true;
        }


        // Cancel an existing client project.
        public async Task<bool> CancelProjectAsync(
            int userId, int projectId)
        {
            if (projectId <= 0)
                return false;

            using var connection =
                new SqliteConnection(_connectionString);

            await connection.OpenAsync();

            using var command = connection.CreateCommand();

            command.CommandText = @"
        UPDATE Project

        SET ProjectStatus = 'Cancelled'

        WHERE ProjectID = @ProjectID
          AND ProjectStatus = 'Open'

          AND ClientID IN (
              SELECT c.ClientID
              FROM Client c
              JOIN UserAccount u
                  ON c.UserID = u.UserID

              WHERE c.UserID = @UserID
                AND c.AccountStatus = 'Active'
                AND u.UserRole = 'Client'
                AND u.IsActive = 1
          )

          AND NOT EXISTS (
              SELECT 1
              FROM Proposal pr
              WHERE pr.ProjectID = Project.ProjectID
          );
    ";

            command.Parameters.AddWithValue(
                "@ProjectID", projectId);

            command.Parameters.AddWithValue(
                "@UserID", userId);

            int affectedRows =
                await command.ExecuteNonQueryAsync();

            return affectedRows > 0;
        }




    }

    // Represents an available skill from the database.
    public class SkillOption
    {
        public int SkillID { get; set; }

        public string SkillName { get; set; } = string.Empty;
    }

    // Represents a skill selected by the client.
    public class ProjectSkillInput
    {
        public int SkillID { get; set; }

        public string RequiredLevel { get; set; } = "Intermediate";

        public string? Notes { get; set; }
    }


    public class ClientProjectItem
    {
        public int ProjectID { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public decimal Budget { get; set; }

        public string Deadline { get; set; } = string.Empty;

        public string ProjectStatus { get; set; } = string.Empty;

        public string PostedDate { get; set; } = string.Empty;

        public int ProposalCount { get; set; }

        public string Skills { get; set; } = string.Empty;
    }


    public class EditableProject
    {
        public int ProjectID { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public decimal Budget { get; set; }

        public DateTime Deadline { get; set; }

        public List<ProjectSkillInput> Requirements { get; set; }
            = new();
    }


}
