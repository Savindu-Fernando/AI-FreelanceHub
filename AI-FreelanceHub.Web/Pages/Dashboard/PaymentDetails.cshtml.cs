
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.Sqlite;

namespace AI_FreelanceHub.Web.Pages.Dashboard
{
    [Authorize(Roles = "Admin")]
    public class PaymentDetailsModel : PageModel
    {
        private readonly string _connectionString;
        private readonly ILogger<PaymentDetailsModel> _logger;

        public PaymentDetailsModel(
            IConfiguration configuration,
            ILogger<PaymentDetailsModel> logger)
        {
            _connectionString = configuration
                .GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Database connection string not found.");

            _logger = logger;
        }

        public PaymentRecord? Payment { get; private set; }

        public string? DatabaseError { get; private set; }

        public async Task<IActionResult> OnGetAsync(long id)
        {
            if (id <= 0)
            {
                return NotFound();
            }

            try
            {
                await using var connection =
                    new SqliteConnection(_connectionString);

                await connection.OpenAsync();

                await using var command = connection.CreateCommand();

                command.CommandText = """
                    SELECT
                        p.PaymentID,
                        p.AssignmentID,
                        p.Amount,
                        p.PlatformFee,
                        p.PaymentDate,
                        p.PaymentMethod,
                        p.PaymentStatus,
                        p.VerifiedByAdminID,
                        pr.Title,
                        c.OrganizationName,
                        c.ContactPerson,
                        c.Phone,
                        c.Country,
                        f.FirstName || ' ' || f.LastName,
                        f.Phone,
                        f.Country,
                        f.HourlyRate
                    FROM Payment p
                    INNER JOIN Assignment a
                        ON p.AssignmentID = a.AssignmentID
                    INNER JOIN Project pr
                        ON a.ProjectID = pr.ProjectID
                    INNER JOIN Client c
                        ON pr.ClientID = c.ClientID
                    INNER JOIN Freelancer f
                        ON a.FreelancerID = f.FreelancerID
                    WHERE p.PaymentID = @PaymentID
                    LIMIT 1;
                    """;

                command.Parameters.AddWithValue("@PaymentID", id);

                await using var reader =
                    await command.ExecuteReaderAsync();

                if (!await reader.ReadAsync())
                {
                    return NotFound();
                }

                Payment = new PaymentRecord
                {
                    PaymentID = reader.GetInt64(0),
                    AssignmentID = reader.GetInt64(1),
                    Amount = reader.GetDecimal(2),
                    PlatformFee = reader.GetDecimal(3),
                    PaymentDate = reader.IsDBNull(4) ? "" : reader.GetString(4),
                    PaymentMethod = reader.IsDBNull(5) ? "" : reader.GetString(5),
                    PaymentStatus = reader.IsDBNull(6) ? "" : reader.GetString(6),
                    VerifiedByAdminID = reader.IsDBNull(7) ? null : reader.GetInt64(7),
                    ProjectTitle = reader.IsDBNull(8) ? "" : reader.GetString(8),
                    ClientName = reader.IsDBNull(9) ? "" : reader.GetString(9),
                    ClientContactPerson = reader.IsDBNull(10) ? "" : reader.GetString(10),
                    ClientPhone = reader.IsDBNull(11) ? "" : reader.GetString(11),
                    ClientCountry = reader.IsDBNull(12) ? "" : reader.GetString(12),
                    FreelancerName = reader.IsDBNull(13) ? "" : reader.GetString(13),
                    FreelancerPhone = reader.IsDBNull(14) ? "" : reader.GetString(14),
                    FreelancerCountry = reader.IsDBNull(15) ? "" : reader.GetString(15),
                    FreelancerHourlyRate = reader.IsDBNull(16) ? 0 : reader.GetDecimal(16)
                };

                return Page();
            }
            catch (SqliteException ex)
            {
                _logger.LogError(ex,
                    "Database error loading payment {PaymentID}.", id);

                DatabaseError =
                    "Unable to load payment details. Please try again.";

                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Unexpected error loading payment {PaymentID}.", id);

                DatabaseError =
                    "An unexpected error occurred while loading payment details.";

                return Page();
            }
        }

        public class PaymentRecord
        {
            public long PaymentID { get; set; }
            public long AssignmentID { get; set; }
            public decimal Amount { get; set; }
            public decimal PlatformFee { get; set; }
            public string PaymentDate { get; set; } = "";
            public string PaymentMethod { get; set; } = "";
            public string PaymentStatus { get; set; } = "";
            public long? VerifiedByAdminID { get; set; }
            public string ProjectTitle { get; set; } = "";
            public string ClientName { get; set; } = "";
            public string ClientContactPerson { get; set; } = "";
            public string ClientPhone { get; set; } = "";
            public string ClientCountry { get; set; } = "";
            public string FreelancerName { get; set; } = "";
            public string FreelancerPhone { get; set; } = "";
            public string FreelancerCountry { get; set; } = "";
            public decimal FreelancerHourlyRate { get; set; }
        }
    }
}
