using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.Sqlite;

namespace AI_FreelanceHub.Web.Pages.Dashboard
{
    [Authorize(Roles = "Admin")]
    public class AIServicesModel : PageModel
    {
        private readonly string _connectionString;
        private readonly ILogger<AIServicesModel> _logger;

        public AIServicesModel(
            IConfiguration configuration,
            ILogger<AIServicesModel> logger)
        {
            _connectionString = configuration
                .GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Database connection string not found.");

            _logger = logger;
        }

        // Page data
        public List<ServiceRecord> Services { get; private set; } = new();
        public List<CategoryOption> Categories { get; private set; } = new();

        // Statistics
        public long TotalServices { get; private set; }
        public long TotalCategories { get; private set; }
        public long TotalFreelancerAssociations { get; private set; }
        public decimal AverageBasePrice { get; private set; }

        // Search and filter
        [BindProperty(SupportsGet = true)]
        public string? SearchTerm { get; set; }

        [BindProperty(SupportsGet = true)]
        public int CategoryFilter { get; set; }

        // Add and edit form
        [BindProperty]
        public ServiceInput Input { get; set; } = new();

        [BindProperty]
        public int? EditServiceID { get; set; }

        // Notifications
        public string? DatabaseError { get; private set; }

        [TempData]
        public string? SuccessMessage { get; set; }

        [TempData]
        public string? ErrorMessage { get; set; }

        public async Task OnGetAsync()
        {
            await LoadPageDataAsync();
        }

        // Load statistics, categories and services
        private async Task LoadPageDataAsync()
        {
            try
            {
                await using var connection =
                    new SqliteConnection(_connectionString);

                await connection.OpenAsync();

                await LoadStatisticsAsync(connection);
                await LoadCategoriesAsync(connection);
                await LoadServicesAsync(connection);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading AI Services page.");

                DatabaseError =
                    "Unable to load AI services. Please check the database connection.";
            }
        }

        // Load dashboard statistics
        private async Task LoadStatisticsAsync(
            SqliteConnection connection)
        {
            await using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT
                    (SELECT COUNT(*) FROM AIService),
                    (SELECT COUNT(*) FROM AISkillCategory),
                    (SELECT COUNT(*) FROM FreelancerService),
                    (SELECT COALESCE(AVG(BasePrice), 0) FROM AIService);
                """;

            await using var reader =
                await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                TotalServices = reader.GetInt64(0);
                TotalCategories = reader.GetInt64(1);
                TotalFreelancerAssociations = reader.GetInt64(2);
                AverageBasePrice = Convert.ToDecimal(reader.GetValue(3));
            }
        }

        // Load categories for the dropdown
        private async Task LoadCategoriesAsync(
            SqliteConnection connection)
        {
            Categories.Clear();

            await using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT CategoryID, CategoryName
                FROM AISkillCategory
                ORDER BY CategoryName COLLATE NOCASE;
                """;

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

        // Load services with category and freelancer association counts
        private async Task LoadServicesAsync(
            SqliteConnection connection)
        {
            Services.Clear();

            await using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT
                    s.ServiceID,
                    s.ServiceName,
                    s.CategoryID,
                    c.CategoryName,
                    COALESCE(s.Description, ''),
                    s.BasePrice,
                    (
                        SELECT COUNT(*)
                        FROM FreelancerService fs
                        WHERE fs.ServiceID = s.ServiceID
                    )
                FROM AIService s
                INNER JOIN AISkillCategory c
                    ON s.CategoryID = c.CategoryID
                WHERE
                    (@SearchTerm = ''
                     OR s.ServiceName LIKE @SearchPattern
                     OR c.CategoryName LIKE @SearchPattern)
                    AND (@CategoryFilter = 0
                         OR s.CategoryID = @CategoryFilter)
                ORDER BY
                    c.CategoryName COLLATE NOCASE,
                    s.ServiceName COLLATE NOCASE;
                """;

            string search = SearchTerm?.Trim() ?? string.Empty;

            command.Parameters.AddWithValue("@SearchTerm", search);
            command.Parameters.AddWithValue(
                "@SearchPattern", "%" + search + "%");
            command.Parameters.AddWithValue(
                "@CategoryFilter", CategoryFilter);

            await using var reader =
                await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                Services.Add(new ServiceRecord
                {
                    ServiceID = reader.GetInt32(0),
                    ServiceName = reader.GetString(1),
                    CategoryID = reader.GetInt32(2),
                    CategoryName = reader.GetString(3),
                    Description = reader.GetString(4),
                    BasePrice = Convert.ToDecimal(reader.GetValue(5)),
                    FreelancerCount = reader.GetInt64(6)
                });
            }
        }

        // Add service
        public async Task<IActionResult> OnPostCreateAsync()
        {
            NormalizeInput();

            if (!ModelState.IsValid)
            {
                return await ReloadPageAsync();
            }

            try
            {
                await using var connection =
                    new SqliteConnection(_connectionString);

                await connection.OpenAsync();

                if (await ServiceNameExistsAsync(
                    connection, Input.ServiceName))
                {
                    ModelState.AddModelError(
                        "Input.ServiceName",
                        "This service name already exists.");

                    return await ReloadPageAsync();
                }

                await using var command = connection.CreateCommand();

                command.CommandText = """
                    INSERT INTO AIService
                        (CategoryID, ServiceName, Description, BasePrice)
                    VALUES
                        (@CategoryID, @ServiceName, @Description, @BasePrice);
                    """;

                command.Parameters.AddWithValue(
                    "@CategoryID", Input.CategoryID);

                command.Parameters.AddWithValue(
                    "@ServiceName", Input.ServiceName);

                command.Parameters.AddWithValue(
                    "@Description",
                    string.IsNullOrWhiteSpace(Input.Description)
                        ? DBNull.Value
                        : Input.Description);

                command.Parameters.AddWithValue(
                    "@BasePrice", Input.BasePrice);

                await command.ExecuteNonQueryAsync();

                SuccessMessage = "AI service added successfully.";
                return RedirectToPage();
            }
            catch (SqliteException ex)
            {
                _logger.LogError(ex, "Error adding AI service.");

                ErrorMessage =
                    "Unable to add the service. Check the details and try again.";

                return RedirectToPage();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error adding AI service.");

                ErrorMessage = "An unexpected error occurred.";
                return RedirectToPage();
            }
        }

        // Update service
        public async Task<IActionResult> OnPostUpdateAsync()
        {
            NormalizeInput();

            if (!EditServiceID.HasValue || EditServiceID.Value <= 0)
            {
                ErrorMessage = "Invalid service selected.";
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

                if (await ServiceNameExistsAsync(
                    connection,
                    Input.ServiceName,
                    EditServiceID.Value))
                {
                    ModelState.AddModelError(
                        "Input.ServiceName",
                        "Another service already uses this name.");

                    return await ReloadPageAsync();
                }

                await using var command = connection.CreateCommand();

                command.CommandText = """
                    UPDATE AIService
                    SET
                        CategoryID = @CategoryID,
                        ServiceName = @ServiceName,
                        Description = @Description,
                        BasePrice = @BasePrice
                    WHERE ServiceID = @ServiceID;
                    """;

                command.Parameters.AddWithValue(
                    "@CategoryID", Input.CategoryID);

                command.Parameters.AddWithValue(
                    "@ServiceName", Input.ServiceName);

                command.Parameters.AddWithValue(
                    "@Description",
                    string.IsNullOrWhiteSpace(Input.Description)
                        ? DBNull.Value
                        : Input.Description);

                command.Parameters.AddWithValue(
                    "@BasePrice", Input.BasePrice);

                command.Parameters.AddWithValue(
                    "@ServiceID", EditServiceID.Value);

                int affectedRows =
                    await command.ExecuteNonQueryAsync();

                if (affectedRows == 0)
                {
                    ErrorMessage = "Service not found.";
                }
                else
                {
                    SuccessMessage = "AI service updated successfully.";
                }

                return RedirectToPage();
            }
            catch (SqliteException ex)
            {
                _logger.LogError(ex, "Error updating AI service.");

                ErrorMessage =
                    "Unable to update the service. Check the details and try again.";

                return RedirectToPage();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error updating AI service.");

                ErrorMessage = "An unexpected error occurred.";
                return RedirectToPage();
            }
        }

        // Delete service
        public async Task<IActionResult> OnPostDeleteAsync(int serviceId)
        {
            if (serviceId <= 0)
            {
                ErrorMessage = "Invalid service selected.";
                return RedirectToPage();
            }

            try
            {
                await using var connection =
                    new SqliteConnection(_connectionString);

                await connection.OpenAsync();

                using var transaction = connection.BeginTransaction();

                await using var checkCommand = connection.CreateCommand();

                checkCommand.Transaction = transaction;

                checkCommand.CommandText = """
                    SELECT COUNT(*)
                    FROM FreelancerService
                    WHERE ServiceID = @ServiceID;
                    """;

                checkCommand.Parameters.AddWithValue(
                    "@ServiceID", serviceId);

                long freelancerCount = Convert.ToInt64(
                    await checkCommand.ExecuteScalarAsync() ?? 0L);

                if (freelancerCount > 0)
                {
                    transaction.Rollback();

                    ErrorMessage =
                        $"This service cannot be deleted because {freelancerCount} freelancer association(s) are linked to it.";

                    return RedirectToPage();
                }

                await using var deleteCommand = connection.CreateCommand();

                deleteCommand.Transaction = transaction;

                deleteCommand.CommandText = """
                    DELETE FROM AIService
                    WHERE ServiceID = @ServiceID;
                    """;

                deleteCommand.Parameters.AddWithValue(
                    "@ServiceID", serviceId);

                int affectedRows =
                    await deleteCommand.ExecuteNonQueryAsync();

                if (affectedRows == 0)
                {
                    transaction.Rollback();
                    ErrorMessage = "Service not found.";
                    return RedirectToPage();
                }

                transaction.Commit();

                SuccessMessage = "AI service deleted successfully.";
                return RedirectToPage();
            }
            catch (SqliteException ex)
            {
                _logger.LogError(
                    ex, "Error deleting AI service {ServiceID}.", serviceId);

                ErrorMessage =
                    "Unable to delete the service. It may still be in use.";

                return RedirectToPage();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex, "Unexpected error deleting AI service {ServiceID}.",
                    serviceId);

                ErrorMessage = "An unexpected error occurred.";
                return RedirectToPage();
            }
        }

        // Normalize form input
        private void NormalizeInput()
        {
            Input.ServiceName = Input.ServiceName?.Trim() ?? "";
            Input.Description = Input.Description?.Trim();
        }

        // Check service name uniqueness
        private async Task<bool> ServiceNameExistsAsync(
            SqliteConnection connection,
            string serviceName,
            int? excludedServiceID = null)
        {
            await using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT COUNT(*)
                FROM AIService
                WHERE ServiceName = @ServiceName
                  AND (
                      @ExcludedID IS NULL
                      OR ServiceID <> @ExcludedID
                  );
                """;

            command.Parameters.AddWithValue(
                "@ServiceName", serviceName);

            command.Parameters.AddWithValue(
                "@ExcludedID",
                excludedServiceID.HasValue
                    ? excludedServiceID.Value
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
                await LoadServicesAsync(connection);

                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to reload AI Services page.");

                DatabaseError =
                    "Unable to reload service information.";

                return Page();
            }
        }

        // Input model
        public class ServiceInput
        {
            [Required(ErrorMessage = "Service name is required.")]
            [StringLength(
                100,
                ErrorMessage = "Service name cannot exceed 100 characters.")]
            public string ServiceName { get; set; } = "";

            [Range(
                1,
                int.MaxValue,
                ErrorMessage = "Please select a category.")]
            public int CategoryID { get; set; }

            [StringLength(
                500,
                ErrorMessage = "Description cannot exceed 500 characters.")]
            public string? Description { get; set; }

            [Required(ErrorMessage = "Base price is required.")]
            [Range(
                typeof(decimal),
                "0.01",
                "999999999",
                ErrorMessage = "Base price must be greater than zero.")]
            [RegularExpression(
                @"^\d+(\.\d{1,2})?$",
                ErrorMessage = "Base price can have up to two decimal places.")]
            public decimal BasePrice { get; set; }
        }

        // Display model
        public class ServiceRecord
        {
            public int ServiceID { get; set; }
            public string ServiceName { get; set; } = "";
            public int CategoryID { get; set; }
            public string CategoryName { get; set; } = "";
            public string Description { get; set; } = "";
            public decimal BasePrice { get; set; }
            public long FreelancerCount { get; set; }
        }

        // Category dropdown option
        public class CategoryOption
        {
            public int CategoryID { get; set; }
            public string CategoryName { get; set; } = "";
        }
    }
}
