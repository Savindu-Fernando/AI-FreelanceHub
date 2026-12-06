using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Data.Sqlite;

namespace AI_FreelanceHub.Web.Pages.Dashboard
{
    [Authorize(Roles = "Admin")]
    public class PaymentManagementModel : PageModel
    {
        private readonly string _connectionString;
        private readonly ILogger<PaymentManagementModel> _logger;

        public PaymentManagementModel(
            IConfiguration configuration,
            ILogger<PaymentManagementModel> logger)
        {
            _connectionString = configuration
                .GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Database connection string not found.");

            _logger = logger;
        }

        // Search and filter
        [BindProperty(SupportsGet = true)]
        public string? SearchTerm { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? StatusFilter { get; set; }

        // Payment statistics
        public long TotalPayments { get; private set; }

        public long PendingPayments { get; private set; }

        public long PaidPayments { get; private set; }

        public long FailedPayments { get; private set; }

        public decimal TotalPaidAmount { get; private set; }

        public decimal TotalPlatformFees { get; private set; }

        // Payment records
        public List<PaymentRecord> Payments { get; private set; }
            = new();

        // Database error
        public string? DatabaseError { get; private set; }

        public async Task OnGetAsync()
        {
            try
            {
                await using var connection =
                    new SqliteConnection(_connectionString);

                await connection.OpenAsync();

                // Enable foreign-key enforcement.
                await using (var foreignKeyCommand =
                    connection.CreateCommand())
                {
                    foreignKeyCommand.CommandText =
                        "PRAGMA foreign_keys = ON;";

                    await foreignKeyCommand.ExecuteNonQueryAsync();
                }

                // Retrieve payment statistics.
                await LoadPaymentStatisticsAsync(connection);

                // Retrieve payment records.
                await LoadPaymentsAsync(connection);
            }
            catch (SqliteException ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to load Payment Management data.");

                DatabaseError =
                    "Unable to load payment information. Please try again.";
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unexpected error loading Payment Management.");

                DatabaseError =
                    "An unexpected error occurred while loading payments.";
            }
        }

        // Load payment statistics
        private async Task LoadPaymentStatisticsAsync(
            SqliteConnection connection)
        {
            await using var command =
                connection.CreateCommand();

            command.CommandText = """
                SELECT
                    COUNT(*) AS TotalPayments,

                    SUM(
                        CASE
                            WHEN PaymentStatus = 'Pending'
                            THEN 1 ELSE 0
                        END
                    ) AS PendingPayments,

                    SUM(
                        CASE
                            WHEN PaymentStatus = 'Paid'
                            THEN 1 ELSE 0
                        END
                    ) AS PaidPayments,

                    SUM(
                        CASE
                            WHEN PaymentStatus = 'Failed'
                            THEN 1 ELSE 0
                        END
                    ) AS FailedPayments,

                    COALESCE(
                        SUM(
                            CASE
                                WHEN PaymentStatus = 'Paid'
                                THEN Amount ELSE 0
                            END
                        ), 0
                    ) AS TotalPaidAmount,

                    COALESCE(
                        SUM(
                            CASE
                                WHEN PaymentStatus = 'Paid'
                                THEN PlatformFee ELSE 0
                            END
                        ), 0
                    ) AS TotalPlatformFees

                FROM Payment;
                """;

            await using var reader =
                await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                TotalPayments = reader.GetInt64(0);
                PendingPayments = reader.GetInt64(1);
                PaidPayments = reader.GetInt64(2);
                FailedPayments = reader.GetInt64(3);

                TotalPaidAmount = reader.GetDecimal(4);
                TotalPlatformFees = reader.GetDecimal(5);
            }
        }

        // Load and filter payment records
        private async Task LoadPaymentsAsync(
            SqliteConnection connection)
        {
            await using var command =
                connection.CreateCommand();

            var sql = """
                SELECT
                    p.PaymentID,
                    p.AssignmentID,
                    p.Amount,
                    p.PlatformFee,
                    p.PaymentDate,
                    p.PaymentMethod,
                    p.PaymentStatus,
                    p.VerifiedByAdminID,

                    pr.Title AS ProjectTitle,

                    c.OrganizationName AS ClientName,

                    f.FirstName || ' ' || f.LastName
                        AS FreelancerName

                FROM Payment p

                INNER JOIN Assignment a
                    ON p.AssignmentID = a.AssignmentID

                INNER JOIN Project pr
                    ON a.ProjectID = pr.ProjectID

                INNER JOIN Client c
                    ON pr.ClientID = c.ClientID

                INNER JOIN Freelancer f
                    ON a.FreelancerID = f.FreelancerID

                WHERE 1 = 1
                """;

            // Apply status filter.
            if (!string.IsNullOrWhiteSpace(StatusFilter) &&
                StatusFilter != "All")
            {
                sql += "\n AND p.PaymentStatus = @StatusFilter";

                command.Parameters.AddWithValue(
                    "@StatusFilter", StatusFilter);
            }

            // Apply search filter.
            if (!string.IsNullOrWhiteSpace(SearchTerm))
            {
                sql += """
                    
                    AND (
                        CAST(p.PaymentID AS TEXT) LIKE @Search
                        OR CAST(p.AssignmentID AS TEXT) LIKE @Search
                        OR pr.Title LIKE @Search
                        OR c.OrganizationName LIKE @Search
                        OR (f.FirstName || ' ' || f.LastName) LIKE @Search
                    )
                    """;

                command.Parameters.AddWithValue(
                    "@Search",
                    $"%{SearchTerm.Trim()}%");
            }

            // Sort newest payment records first.
            sql += "\n ORDER BY p.PaymentDate DESC, p.PaymentID DESC;";

            command.CommandText = sql;

            await using var reader =
                await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                Payments.Add(new PaymentRecord
                {
                    PaymentID = reader.GetInt64(0),
                    AssignmentID = reader.GetInt64(1),
                    Amount = reader.GetDecimal(2),
                    PlatformFee = reader.GetDecimal(3),
                    PaymentDate = reader.GetString(4),
                    PaymentMethod = reader.GetString(5),
                    PaymentStatus = reader.GetString(6),

                    VerifiedByAdminID = reader.IsDBNull(7)
                        ? null
                        : reader.GetInt64(7),

                    ProjectTitle = reader.GetString(8),
                    ClientName = reader.GetString(9),
                    FreelancerName = reader.GetString(10)
                });
            }
        }

        // Payment record model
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

            public string FreelancerName { get; set; } = "";
        }
    }
}
