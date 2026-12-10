using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.Sqlite;

namespace AI_FreelanceHub.Web.Pages.Dashboard
{
    [Authorize(Roles = "Admin")]
    public class AICategoriesModel : PageModel
    {
        private readonly string _connectionString;
        private readonly ILogger<AICategoriesModel> _logger;

        public AICategoriesModel(
            IConfiguration configuration,
            ILogger<AICategoriesModel> logger)
        {
            _connectionString = configuration
                .GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Database connection string not found.");

            _logger = logger;
        }

        // Search
        [BindProperty(SupportsGet = true)]
        public string? SearchTerm { get; set; }

        // Category records
        public List<CategoryRecord> Categories { get; private set; }
            = new();

        // Statistics
        public long TotalCategories { get; private set; }
        public long TotalSkills { get; private set; }
        public long TotalServices { get; private set; }

        // Add and edit form
        [BindProperty]
        public CategoryInput Input { get; set; } = new();

        // Editing state
        [BindProperty]
        public int? EditCategoryID { get; set; }

        // Notifications
        public string? DatabaseError { get; private set; }

        [TempData]
        public string? SuccessMessage { get; set; }

        [TempData]
        public string? ErrorMessage { get; set; }

        // Load page
        public async Task OnGetAsync()
        {
            try
            {
                await using var connection =
                    new SqliteConnection(_connectionString);

                await connection.OpenAsync();

                await LoadStatisticsAsync(connection);
                await LoadCategoriesAsync(connection);
            }
            catch (SqliteException ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to load AI Categories.");

                DatabaseError =
                    "Unable to load AI categories. Please try again.";
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unexpected error loading AI Categories.");

                DatabaseError =
                    "An unexpected error occurred while loading categories.";
            }
        }

        // Load statistics
        private async Task LoadStatisticsAsync(
            SqliteConnection connection)
        {
            await using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT
                    (SELECT COUNT(*) FROM AISkillCategory),
                    (SELECT COUNT(*) FROM AISkill),
                    (SELECT COUNT(*) FROM AIService);
                """;

            await using var reader =
                await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                TotalCategories = reader.GetInt64(0);
                TotalSkills = reader.GetInt64(1);
                TotalServices = reader.GetInt64(2);
            }
        }

        // Load categories with skill and service counts
        private async Task LoadCategoriesAsync(
            SqliteConnection connection)
        {
            await using var command = connection.CreateCommand();

            var sql = """
                SELECT
                    c.CategoryID,
                    c.CategoryName,
                    c.Description,

                    (
                        SELECT COUNT(*)
                        FROM AISkill s
                        WHERE s.CategoryID = c.CategoryID
                    ) AS SkillCount,

                    (
                        SELECT COUNT(*)
                        FROM AIService a
                        WHERE a.CategoryID = c.CategoryID
                    ) AS ServiceCount

                FROM AISkillCategory c
                WHERE 1 = 1
                """;

            if (!string.IsNullOrWhiteSpace(SearchTerm))
            {
                sql += """

                    AND (
                        c.CategoryName LIKE @Search
                        OR COALESCE(c.Description, '') LIKE @Search
                    )
                    """;

                command.Parameters.AddWithValue(
                    "@Search",
                    $"%{SearchTerm.Trim()}%");
            }

            sql += "\n ORDER BY c.CategoryName COLLATE NOCASE;";

            command.CommandText = sql;

            await using var reader =
                await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                Categories.Add(new CategoryRecord
                {
                    CategoryID = reader.GetInt32(0),
                    CategoryName = reader.GetString(1),

                    Description = reader.IsDBNull(2)
                        ? ""
                        : reader.GetString(2),

                    SkillCount = reader.GetInt64(3),
                    ServiceCount = reader.GetInt64(4)
                });
            }
        }

        // Add category
        public async Task<IActionResult> OnPostCreateAsync()
        {
            Input.CategoryName =
                Input.CategoryName?.Trim() ?? "";

            Input.Description =
                Input.Description?.Trim() ?? "";

            if (!ModelState.IsValid)
            {
                return await ReloadPageAsync();
            }

            try
            {
                await using var connection =
                    new SqliteConnection(_connectionString);

                await connection.OpenAsync();

                // Check duplicate category name
                if (await CategoryNameExistsAsync(
                    connection,
                    Input.CategoryName))
                {
                    ModelState.AddModelError(
                        "Input.CategoryName",
                        "This category name already exists.");

                    return await ReloadPageAsync();
                }

                await using var command =
                    connection.CreateCommand();

                command.CommandText = """
                    INSERT INTO AISkillCategory
                        (CategoryName, Description)
                    VALUES
                        (@CategoryName, @Description);
                    """;

                command.Parameters.AddWithValue(
                    "@CategoryName",
                    Input.CategoryName);

                command.Parameters.AddWithValue(
                    "@Description",
                    string.IsNullOrWhiteSpace(Input.Description)
                        ? DBNull.Value
                        : Input.Description);

                await command.ExecuteNonQueryAsync();

                SuccessMessage =
                    "AI category added successfully.";

                return RedirectToPage();
            }
            catch (SqliteException ex)
            {
                _logger.LogError(
                    ex,
                    "Error adding AI category.");

                ErrorMessage =
                    "Unable to add the category. Please try again.";

                return RedirectToPage();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unexpected error adding AI category.");

                ErrorMessage =
                    "An unexpected error occurred.";

                return RedirectToPage();
            }
        }

        // Update category
        public async Task<IActionResult> OnPostUpdateAsync()
        {
            Input.CategoryName =
                Input.CategoryName?.Trim() ?? "";

            Input.Description =
                Input.Description?.Trim() ?? "";

            if (!EditCategoryID.HasValue ||
                EditCategoryID.Value <= 0)
            {
                ErrorMessage = "Invalid category selected.";
                return RedirectToPage();
            }

            if (!ModelState.IsValid)
            {
                return await ReloadPageAsync();
            }

            try
            {
                await using var connection =
                    new SqliteConnection(_connectionString);

                await connection.OpenAsync();

                // Check duplicate category name
                if (await CategoryNameExistsAsync(
                    connection,
                    Input.CategoryName,
                    EditCategoryID.Value))
                {
                    ModelState.AddModelError(
                        "Input.CategoryName",
                        "Another category already uses this name.");

                    return await ReloadPageAsync();
                }

                await using var command =
                    connection.CreateCommand();

                command.CommandText = """
                    UPDATE AISkillCategory
                    SET
                        CategoryName = @CategoryName,
                        Description = @Description
                    WHERE CategoryID = @CategoryID;
                    """;

                command.Parameters.AddWithValue(
                    "@CategoryName",
                    Input.CategoryName);

                command.Parameters.AddWithValue(
                    "@Description",
                    string.IsNullOrWhiteSpace(Input.Description)
                        ? DBNull.Value
                        : Input.Description);

                command.Parameters.AddWithValue(
                    "@CategoryID",
                    EditCategoryID.Value);

                int affectedRows =
                    await command.ExecuteNonQueryAsync();

                if (affectedRows == 0)
                {
                    ErrorMessage = "Category not found.";
                }
                else
                {
                    SuccessMessage =
                        "AI category updated successfully.";
                }

                return RedirectToPage();
            }
            catch (SqliteException ex)
            {
                _logger.LogError(
                    ex,
                    "Error updating AI category.");

                ErrorMessage =
                    "Unable to update the category. Please try again.";

                return RedirectToPage();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unexpected error updating AI category.");

                ErrorMessage =
                    "An unexpected error occurred.";

                return RedirectToPage();
            }
        }

        // Delete category
        public async Task<IActionResult> OnPostDeleteAsync(int id)
        {
            if (id <= 0)
            {
                ErrorMessage = "Invalid category selected.";
                return RedirectToPage();
            }

            try
            {
                await using var connection =
                    new SqliteConnection(_connectionString);

                await connection.OpenAsync();

                // Correct SQLite transaction type
                using var transaction =
                    connection.BeginTransaction();

                // Check whether skills or services depend on category
                await using var checkCommand =
                    connection.CreateCommand();

                checkCommand.Transaction = transaction;

                checkCommand.CommandText = """
                    SELECT
                        (SELECT COUNT(*)
                         FROM AISkill
                         WHERE CategoryID = @CategoryID),

                        (SELECT COUNT(*)
                         FROM AIService
                         WHERE CategoryID = @CategoryID);
                    """;

                checkCommand.Parameters.AddWithValue(
                    "@CategoryID",
                    id);

                long skillCount;
                long serviceCount;

                await using (var reader =
                    await checkCommand.ExecuteReaderAsync())
                {
                    await reader.ReadAsync();

                    skillCount = reader.GetInt64(0);
                    serviceCount = reader.GetInt64(1);
                }

                if (skillCount > 0 || serviceCount > 0)
                {
                    await transaction.RollbackAsync();

                    ErrorMessage =
                        $"This category cannot be deleted because it has " +
                        $"{skillCount} skill(s) and {serviceCount} service(s) associated with it.";

                    return RedirectToPage();
                }

                await using var deleteCommand =
                    connection.CreateCommand();

                deleteCommand.Transaction = transaction;

                deleteCommand.CommandText = """
                    DELETE FROM AISkillCategory
                    WHERE CategoryID = @CategoryID;
                    """;

                deleteCommand.Parameters.AddWithValue(
                    "@CategoryID",
                    id);

                int affectedRows =
                    await deleteCommand.ExecuteNonQueryAsync();

                if (affectedRows == 0)
                {
                    await transaction.RollbackAsync();

                    ErrorMessage = "Category not found.";

                    return RedirectToPage();
                }

                await transaction.CommitAsync();

                SuccessMessage =
                    "AI category deleted successfully.";

                return RedirectToPage();
            }
            catch (SqliteException ex)
            {
                _logger.LogError(
                    ex,
                    "Error deleting AI category {CategoryID}.",
                    id);

                ErrorMessage =
                    "Unable to delete the category. It may still be in use.";

                return RedirectToPage();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unexpected error deleting AI category {CategoryID}.",
                    id);

                ErrorMessage =
                    "An unexpected error occurred.";

                return RedirectToPage();
            }
        }

        // Check category name uniqueness
        private async Task<bool> CategoryNameExistsAsync(
            SqliteConnection connection,
            string categoryName,
            int? excludedCategoryID = null)
        {
            await using var command =
                connection.CreateCommand();

            command.CommandText = """
                SELECT COUNT(*)
                FROM AISkillCategory
                WHERE CategoryName = @CategoryName
                  AND (
                      @ExcludedID IS NULL
                      OR CategoryID <> @ExcludedID
                  );
                """;

            command.Parameters.AddWithValue(
                "@CategoryName",
                categoryName);

            command.Parameters.AddWithValue(
                "@ExcludedID",
                excludedCategoryID.HasValue
                    ? excludedCategoryID.Value
                    : DBNull.Value);

            long count = Convert.ToInt64(
                await command.ExecuteScalarAsync() ?? 0L);

            return count > 0;
        }

        // Reload page after validation errors
        private async Task<IActionResult> ReloadPageAsync()
        {
            try
            {
                await using var connection =
                    new SqliteConnection(_connectionString);

                await connection.OpenAsync();

                await LoadStatisticsAsync(connection);
                await LoadCategoriesAsync(connection);

                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to reload AI Categories page.");

                DatabaseError =
                    "Unable to reload category information.";

                return Page();
            }
        }

        // Category input model
        public class CategoryInput
        {
            [Required(ErrorMessage = "Category name is required.")]
            [StringLength(
                50,
                ErrorMessage = "Category name cannot exceed 50 characters.")]
            public string CategoryName { get; set; } = "";

            [StringLength(
                200,
                ErrorMessage = "Description cannot exceed 200 characters.")]
            public string? Description { get; set; }
        }

        // Category display model
        public class CategoryRecord
        {
            public int CategoryID { get; set; }

            public string CategoryName { get; set; } = "";

            public string Description { get; set; } = "";

            public long SkillCount { get; set; }

            public long ServiceCount { get; set; }
        }
    }
}
