
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Data.Sqlite;

namespace AI_FreelanceHub.Web.Pages
{
    [AllowAnonymous]
    public class ServicesModel : PageModel
    {
        private readonly string _connectionString;
        private readonly ILogger<ServicesModel> _logger;

        public ServicesModel(
            IConfiguration configuration,
            ILogger<ServicesModel> logger)
        {
            _connectionString = configuration
                .GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Database connection string not found.");

            _logger = logger;
        }

        // Model representing an AI service category
        public class ServiceCategory
        {
            public int CategoryID { get; set; }

            public string CategoryName { get; set; } = string.Empty;

            public string Description { get; set; } = string.Empty;
        }

        // Store the categories retrieved from SQLite
        public List<ServiceCategory> Categories { get; set; } = new();

        public string? ErrorMessage { get; set; }

        public async Task OnGetAsync()
        {
            try
            {
                // Open database connection
                await using var connection =
                    new SqliteConnection(_connectionString);

                await connection.OpenAsync();

                // Retrieve all AI categories
                using var command = connection.CreateCommand();

                command.CommandText = @"
                    SELECT CategoryID,
                           CategoryName,
                           Description
                    FROM AISkillCategory
                    ORDER BY CategoryName;";

                await using var reader =
                    await command.ExecuteReaderAsync();

                // Add each database record to the list
                while (await reader.ReadAsync())
                {
                    Categories.Add(new ServiceCategory
                    {
                        CategoryID = reader.GetInt32(0),

                        CategoryName = reader.GetString(1),

                        Description = reader.IsDBNull(2)
                            ? "No description available."
                            : reader.GetString(2)
                    });
                }
            }
            catch (SqliteException ex)
            {
                _logger.LogError(
                    ex, "Failed to retrieve AI service categories.");

                ErrorMessage =
                    "Unable to load AI services. Please try again later.";
            }
        }
    }
}
