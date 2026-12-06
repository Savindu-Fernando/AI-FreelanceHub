using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.Sqlite;

namespace AI_FreelanceHub.Web.Pages.Dashboard
{
    [Authorize(Roles = "Admin")]
    public class AISkillsModel : PageModel
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<AISkillsModel> _logger;

        public AISkillsModel(
            IConfiguration configuration,
            ILogger<AISkillsModel> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public List<SkillRecord> Skills { get; set; } = new();

        public List<CategoryOption> Categories { get; set; } = new();

        public int TotalSkills { get; set; }
        public int TotalCategories { get; set; }
        public int TotalFreelancerSkills { get; set; }
        public int TotalProjectRequirements { get; set; }

        [BindProperty(SupportsGet = true)]
        public string SearchTerm { get; set; } = string.Empty;

        [BindProperty(SupportsGet = true)]
        public int CategoryFilter { get; set; }

        [BindProperty]
        public SkillInput Input { get; set; } = new();

        [BindProperty]
        public int EditSkillID { get; set; }

        public string? DatabaseError { get; set; }

        [TempData]
        public string? SuccessMessage { get; set; }

        [TempData]
        public string? ErrorMessage { get; set; }

        private string ConnectionString =>
            _configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "DefaultConnection is not configured.");

        public async Task OnGetAsync()
        {
            await LoadPageDataAsync();
        }

        private async Task LoadPageDataAsync()
        {
            try
            {
                await using var connection =
                    new SqliteConnection(ConnectionString);

                await connection.OpenAsync();

                await using (var statsCommand = connection.CreateCommand())
                {
                    statsCommand.CommandText = @"
                        SELECT
                            (SELECT COUNT(*) FROM AISkill),
                            (SELECT COUNT(*) FROM AISkillCategory),
                            (SELECT COUNT(*) FROM FreelancerSkill),
                            (SELECT COUNT(*) FROM ProjectRequirement);";

                    await using var reader =
                        await statsCommand.ExecuteReaderAsync();

                    if (await reader.ReadAsync())
                    {
                        TotalSkills = reader.GetInt32(0);
                        TotalCategories = reader.GetInt32(1);
                        TotalFreelancerSkills = reader.GetInt32(2);
                        TotalProjectRequirements = reader.GetInt32(3);
                    }
                }

                await LoadCategoriesAsync(connection);
                await LoadSkillsAsync(connection);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading AI Skills page.");

                DatabaseError =
                    "Unable to load AI skills. Please check the database connection.";
            }
        }

        private async Task LoadCategoriesAsync(SqliteConnection connection)
        {
            Categories.Clear();

            await using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT CategoryID, CategoryName
                FROM AISkillCategory
                ORDER BY CategoryName COLLATE NOCASE;";

            await using var reader =
                await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                Categories.Add(new CategoryOption
                {
                    CategoryID = reader.GetInt32(0),
                    CategoryName = reader.GetString(1)
                });
            }
        }

        private async Task LoadSkillsAsync(SqliteConnection connection)
        {
            Skills.Clear();

            await using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT
                    s.SkillID,
                    s.SkillName,
                    s.CategoryID,
                    c.CategoryName,
                    (SELECT COUNT(*)
                     FROM FreelancerSkill fs
                     WHERE fs.SkillID = s.SkillID),
                    (SELECT COUNT(*)
                     FROM ProjectRequirement pr
                     WHERE pr.SkillID = s.SkillID)
                FROM AISkill s
                INNER JOIN AISkillCategory c
                    ON s.CategoryID = c.CategoryID
                WHERE
                    (@SearchTerm = ''
                     OR s.SkillName LIKE @SearchPattern
                     OR c.CategoryName LIKE @SearchPattern)
                    AND (@CategoryFilter = 0
                         OR s.CategoryID = @CategoryFilter)
                ORDER BY
                    c.CategoryName COLLATE NOCASE,
                    s.SkillName COLLATE NOCASE;";

            command.Parameters.AddWithValue(
                "@SearchTerm",
                SearchTerm?.Trim() ?? string.Empty);

            command.Parameters.AddWithValue(
                "@SearchPattern",
                "%" + (SearchTerm?.Trim() ?? string.Empty) + "%");

            command.Parameters.AddWithValue(
                "@CategoryFilter",
                CategoryFilter);

            await using var reader =
                await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                Skills.Add(new SkillRecord
                {
                    SkillID = reader.GetInt32(0),
                    SkillName = reader.GetString(1),
                    CategoryID = reader.GetInt32(2),
                    CategoryName = reader.GetString(3),
                    FreelancerCount = reader.GetInt32(4),
                    ProjectRequirementCount = reader.GetInt32(5)
                });
            }
        }

        public async Task<IActionResult> OnPostCreateAsync()
        {
            if (!ModelState.IsValid ||
                string.IsNullOrWhiteSpace(Input.SkillName))
            {
                ErrorMessage = "Please provide a valid skill name and category.";
                return RedirectToPage();
            }

            try
            {
                await using var connection =
                    new SqliteConnection(ConnectionString);

                await connection.OpenAsync();

                Input.SkillName = Input.SkillName.Trim();

                await using var command = connection.CreateCommand();

                command.CommandText = @"
                    INSERT INTO AISkill (CategoryID, SkillName)
                    VALUES (@CategoryID, @SkillName);";

                command.Parameters.AddWithValue(
                    "@CategoryID",
                    Input.CategoryID);

                command.Parameters.AddWithValue(
                    "@SkillName",
                    Input.SkillName);

                await command.ExecuteNonQueryAsync();

                SuccessMessage = "AI skill added successfully.";
            }
            catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
            {
                ErrorMessage =
                    "This skill already exists, or the selected category is invalid.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating AI skill.");
                ErrorMessage = "Unable to add the AI skill.";
            }

            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostUpdateAsync()
        {
            if (EditSkillID <= 0 ||
                !ModelState.IsValid ||
                string.IsNullOrWhiteSpace(Input.SkillName))
            {
                ErrorMessage = "Please provide valid skill details.";
                return RedirectToPage();
            }

            try
            {
                await using var connection =
                    new SqliteConnection(ConnectionString);

                await connection.OpenAsync();

                Input.SkillName = Input.SkillName.Trim();

                await using var command = connection.CreateCommand();

                command.CommandText = @"
                    UPDATE AISkill
                    SET SkillName = @SkillName,
                        CategoryID = @CategoryID
                    WHERE SkillID = @SkillID;";

                command.Parameters.AddWithValue(
                    "@SkillName",
                    Input.SkillName);

                command.Parameters.AddWithValue(
                    "@CategoryID",
                    Input.CategoryID);

                command.Parameters.AddWithValue(
                    "@SkillID",
                    EditSkillID);

                int rowsAffected =
                    await command.ExecuteNonQueryAsync();

                SuccessMessage = rowsAffected > 0
                    ? "AI skill updated successfully."
                    : null;

                if (rowsAffected == 0)
                {
                    ErrorMessage =
                        "The selected skill could not be found.";
                }
            }
            catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
            {
                ErrorMessage =
                    "This skill name already exists, or the selected category is invalid.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating AI skill.");
                ErrorMessage = "Unable to update the AI skill.";
            }

            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostDeleteAsync(int skillId)
        {
            if (skillId <= 0)
            {
                return RedirectToPage();
            }

            try
            {
                await using var connection =
                    new SqliteConnection(ConnectionString);

                await connection.OpenAsync();

                // Use a synchronous SQLite transaction so that
                // command.Transaction receives a SqliteTransaction.
                using var transaction = connection.BeginTransaction();

                await using var checkCommand =
                    connection.CreateCommand();

                checkCommand.Transaction = transaction;

                checkCommand.CommandText = @"
                    SELECT
                        (SELECT COUNT(*)
                         FROM FreelancerSkill
                         WHERE SkillID = @SkillID),
                        (SELECT COUNT(*)
                         FROM ProjectRequirement
                         WHERE SkillID = @SkillID);";

                checkCommand.Parameters.AddWithValue(
                    "@SkillID",
                    skillId);

                int freelancerCount = 0;
                int requirementCount = 0;

                await using (var reader =
                    await checkCommand.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        freelancerCount = reader.GetInt32(0);
                        requirementCount = reader.GetInt32(1);
                    }
                }

                if (freelancerCount > 0 || requirementCount > 0)
                {
                    transaction.Rollback();

                    ErrorMessage =
                        "This skill cannot be deleted because it is linked to freelancer profiles or project requirements.";

                    return RedirectToPage();
                }

                await using var deleteCommand =
                    connection.CreateCommand();

                deleteCommand.Transaction = transaction;

                deleteCommand.CommandText = @"
                    DELETE FROM AISkill
                    WHERE SkillID = @SkillID;";

                deleteCommand.Parameters.AddWithValue(
                    "@SkillID",
                    skillId);

                int rowsAffected =
                    await deleteCommand.ExecuteNonQueryAsync();

                transaction.Commit();

                SuccessMessage = rowsAffected > 0
                    ? "AI skill deleted successfully."
                    : null;

                if (rowsAffected == 0)
                {
                    ErrorMessage =
                        "The selected skill could not be found.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting AI skill.");
                ErrorMessage = "Unable to delete the AI skill.";
            }

            return RedirectToPage();
        }

        public class SkillInput
        {
            [Required(ErrorMessage = "Please enter a skill name.")]
            [StringLength(100)]
            public string SkillName { get; set; } = string.Empty;

            [Range(
                1,
                int.MaxValue,
                ErrorMessage = "Please select a category.")]
            public int CategoryID { get; set; }
        }

        public class SkillRecord
        {
            public int SkillID { get; set; }

            public string SkillName { get; set; } = string.Empty;

            public int CategoryID { get; set; }

            public string CategoryName { get; set; } = string.Empty;

            public int FreelancerCount { get; set; }

            public int ProjectRequirementCount { get; set; }
        }

        public class CategoryOption
        {
            public int CategoryID { get; set; }

            public string CategoryName { get; set; } = string.Empty;
        }
    }
}

