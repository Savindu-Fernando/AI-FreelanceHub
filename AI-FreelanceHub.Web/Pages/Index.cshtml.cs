using Microsoft.AspNetCore.Mvc;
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
                using SqliteConnection connection = new SqliteConnection(connectionString);

                await connection.OpenAsync();

                DatabaseStatus = "Connected successfully!";
            }
            catch (Exception ex)
            {
                DatabaseStatus = "Connection failed: " + ex.Message;
            }
        }
    }
}
