using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.Sqlite;

namespace AI_FreelanceHub.Web.Pages
{
    public class IndexModel : PageModel
    {
        private readonly IConfiguration _configuration;

        public string DatabaseStatus { get; set; } = "Not checked";

        public IndexModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task OnGetAsync()
        {
            string connectionString =
                _configuration.GetConnectionString("DefaultConnection")!;

            try
            {
                await using var connection =
                    new SqliteConnection(connectionString);

                await connection.OpenAsync();

                // Count database tables
                await using var tableCommand = connection.CreateCommand();

                tableCommand.CommandText = @"
                    SELECT COUNT(*)
                    FROM sqlite_master
                    WHERE type = 'table'
                    AND name NOT LIKE 'sqlite_%';
                ";

                int tableCount = Convert.ToInt32(
                    await tableCommand.ExecuteScalarAsync());

                // Count sample user records
                await using var userCommand = connection.CreateCommand();

                userCommand.CommandText =
                    "SELECT COUNT(*) FROM UserAccount;";

                int userCount = Convert.ToInt32(
                    await userCommand.ExecuteScalarAsync());

                DatabaseStatus =
                    $"Connected! Tables: {tableCount}/17 | Users: {userCount}/44";
            }
            catch (Exception ex)
            {
                DatabaseStatus = "Connection failed: " + ex.Message;
            }
        }
    }
}