using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.Sqlite;

namespace AI_FreelanceHub.Web.Pages.Dashboard
{
    [Authorize(Roles = "Admin")]
    public class ComplaintsManagementModel : PageModel
    {
        private readonly string _connectionString;
        private readonly ILogger<ComplaintsManagementModel> _logger;

        private static readonly string[] ValidStatuses =
        {
            "Open",
            "Under Review",
            "Resolved",
            "Dismissed"
        };

        public ComplaintsManagementModel(
            IConfiguration configuration,
            ILogger<ComplaintsManagementModel> logger)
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

        // Complaint statistics
        public long TotalComplaints { get; private set; }
        public long OpenComplaints { get; private set; }
        public long UnderReviewComplaints { get; private set; }
        public long ResolvedComplaints { get; private set; }
        public long DismissedComplaints { get; private set; }

        // Complaint records
        public List<ComplaintRecord> Complaints { get; private set; }
            = new();

        // Status update form
        [BindProperty]
        public long ComplaintID { get; set; }

        [BindProperty]
        public string NewStatus { get; set; } = "";

        [BindProperty]
        public string? ResolutionNotes { get; set; }

        // Database error
        public string? DatabaseError { get; private set; }

        // Notifications
        [TempData]
        public string? SuccessMessage { get; set; }

        [TempData]
        public string? ErrorMessage { get; set; }

        // Load page
        public async Task OnGetAsync()
        {
            await LoadPageDataAsync();
        }

        // Load statistics and complaint records
        private async Task LoadPageDataAsync()
        {
            try
            {
                await using var connection =
                    new SqliteConnection(_connectionString);

                await connection.OpenAsync();

                // Enable foreign keys for this connection
                await using (var foreignKeyCommand =
                    connection.CreateCommand())
                {
                    foreignKeyCommand.CommandText =
                        "PRAGMA foreign_keys = ON;";

                    await foreignKeyCommand.ExecuteNonQueryAsync();
                }

                await LoadComplaintStatisticsAsync(connection);
                await LoadComplaintsAsync(connection);
            }
            catch (SqliteException ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to load Complaints Management data.");

                DatabaseError =
                    "Unable to load complaint information. Please try again.";
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unexpected error loading Complaints Management.");

                DatabaseError =
                    "An unexpected error occurred while loading complaints.";
            }
        }

        // Load complaint statistics
        private async Task LoadComplaintStatisticsAsync(
            SqliteConnection connection)
        {
            await using var command =
                connection.CreateCommand();

            command.CommandText = """
                SELECT
                    COUNT(*) AS TotalComplaints,

                    COALESCE(SUM(
                        CASE
                            WHEN ComplaintStatus = 'Open'
                            THEN 1 ELSE 0
                        END
                    ), 0) AS OpenComplaints,

                    COALESCE(SUM(
                        CASE
                            WHEN ComplaintStatus = 'Under Review'
                            THEN 1 ELSE 0
                        END
                    ), 0) AS UnderReviewComplaints,

                    COALESCE(SUM(
                        CASE
                            WHEN ComplaintStatus = 'Resolved'
                            THEN 1 ELSE 0
                        END
                    ), 0) AS ResolvedComplaints,

                    COALESCE(SUM(
                        CASE
                            WHEN ComplaintStatus = 'Dismissed'
                            THEN 1 ELSE 0
                        END
                    ), 0) AS DismissedComplaints

                FROM Complaint;
                """;

            await using var reader =
                await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                TotalComplaints = reader.GetInt64(0);
                OpenComplaints = reader.GetInt64(1);
                UnderReviewComplaints = reader.GetInt64(2);
                ResolvedComplaints = reader.GetInt64(3);
                DismissedComplaints = reader.GetInt64(4);
            }
        }

        // Load and filter complaint records
        private async Task LoadComplaintsAsync(
            SqliteConnection connection)
        {
            Complaints.Clear();

            await using var command =
                connection.CreateCommand();

            var sql = """
                SELECT
                    cp.ComplaintID,
                    cp.AssignmentID,
                    cp.RaisedByType,

                    CASE
                        WHEN cp.RaisedByType = 'Client'
                        THEN c.OrganizationName

                        WHEN cp.RaisedByType = 'Freelancer'
                        THEN f.FirstName || ' ' || f.LastName

                        ELSE 'Unknown'
                    END AS RaisedByName,

                    cp.Description,
                    cp.ComplaintStatus,
                    cp.DateRaised,
                    cp.ResolvedDate,
                    cp.ResolutionNotes,
                    cp.HandledByAdminID,

                    pr.Title AS ProjectTitle

                FROM Complaint cp

                INNER JOIN Assignment a
                    ON cp.AssignmentID = a.AssignmentID

                INNER JOIN Project pr
                    ON a.ProjectID = pr.ProjectID

                LEFT JOIN Client c
                    ON cp.RaisedByClientID = c.ClientID

                LEFT JOIN Freelancer f
                    ON cp.RaisedByFreelancerID = f.FreelancerID

                WHERE 1 = 1
                """;

            // Status filter
            if (!string.IsNullOrWhiteSpace(StatusFilter) &&
                StatusFilter != "All")
            {
                if (ValidStatuses.Contains(StatusFilter))
                {
                    sql += """
                        
                        AND cp.ComplaintStatus = @StatusFilter
                        """;

                    command.Parameters.AddWithValue(
                        "@StatusFilter",
                        StatusFilter);
                }
                else
                {
                    // Ignore invalid status filter values
                    StatusFilter = "All";
                }
            }

            // Search filter
            if (!string.IsNullOrWhiteSpace(SearchTerm))
            {
                sql += """

                    AND (
                        CAST(cp.ComplaintID AS TEXT) LIKE @Search
                        OR CAST(cp.AssignmentID AS TEXT) LIKE @Search
                        OR cp.Description LIKE @Search
                        OR pr.Title LIKE @Search
                        OR c.OrganizationName LIKE @Search
                        OR (f.FirstName || ' ' || f.LastName) LIKE @Search
                    )
                    """;

                command.Parameters.AddWithValue(
                    "@Search",
                    "%" + SearchTerm.Trim() + "%");
            }

            // Newest complaints first
            sql += """
                
                ORDER BY
                    cp.DateRaised DESC,
                    cp.ComplaintID DESC;
                """;

            command.CommandText = sql;

            await using var reader =
                await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                Complaints.Add(new ComplaintRecord
                {
                    ComplaintID = reader.GetInt64(0),

                    AssignmentID = reader.GetInt64(1),

                    RaisedByType = reader.GetString(2),

                    RaisedByName = reader.IsDBNull(3)
                        ? "Unknown"
                        : reader.GetString(3),

                    Description = reader.GetString(4),

                    ComplaintStatus = reader.GetString(5),

                    DateRaised = reader.GetString(6),

                    ResolvedDate = reader.IsDBNull(7)
                        ? null
                        : reader.GetString(7),

                    ResolutionNotes = reader.IsDBNull(8)
                        ? ""
                        : reader.GetString(8),

                    HandledByAdminID = reader.IsDBNull(9)
                        ? null
                        : reader.GetInt64(9),

                    ProjectTitle = reader.GetString(10)
                });
            }
        }

        // Update complaint status and resolution notes
        public async Task<IActionResult> OnPostUpdateStatusAsync()
        {
            // Validate complaint ID
            if (ComplaintID <= 0)
            {
                ErrorMessage = "Invalid complaint selected.";
                return RedirectToPage();
            }

            // Validate status
            if (!ValidStatuses.Contains(NewStatus))
            {
                ErrorMessage = "Please select a valid complaint status.";
                return RedirectToPage();
            }

            // Normalize resolution notes
            ResolutionNotes = ResolutionNotes?.Trim();

            // Get the logged-in user's ID
            var userIdValue =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!long.TryParse(userIdValue, out long userId) ||
                userId <= 0)
            {
                ErrorMessage =
                    "Unable to identify the logged-in administrator.";

                return RedirectToPage();
            }

            try
            {
                await using var connection =
                    new SqliteConnection(_connectionString);

                await connection.OpenAsync();

                // Enable foreign keys
                await using (var foreignKeyCommand =
                    connection.CreateCommand())
                {
                    foreignKeyCommand.CommandText =
                        "PRAGMA foreign_keys = ON;";

                    await foreignKeyCommand.ExecuteNonQueryAsync();
                }

                // Find the AdminID associated with the logged-in UserID
                await using var adminCommand =
                    connection.CreateCommand();

                adminCommand.CommandText = """
                    SELECT AdminID
                    FROM Admin
                    WHERE UserID = @UserID
                    AND Status = 'Active';
                    """;

                adminCommand.Parameters.AddWithValue(
                    "@UserID",
                    userId);

                var adminResult =
                    await adminCommand.ExecuteScalarAsync();

                if (adminResult == null ||
                    adminResult == DBNull.Value)
                {
                    ErrorMessage =
                        "Your administrator account could not be verified.";

                    return RedirectToPage();
                }

                long adminId = Convert.ToInt64(adminResult);

                // Update complaint
                await using var command =
                    connection.CreateCommand();

                command.CommandText = """
                    UPDATE Complaint
                    SET
                        ComplaintStatus = @ComplaintStatus,

                        ResolutionNotes = @ResolutionNotes,

                        HandledByAdminID = @AdminID,

                        ResolvedDate =
                            CASE
                                WHEN @ComplaintStatus IN ('Resolved', 'Dismissed')
                                THEN COALESCE(
                                    ResolvedDate,
                                    CURRENT_TIMESTAMP
                                )
                                ELSE NULL
                            END

                    WHERE ComplaintID = @ComplaintID;
                    """;

                command.Parameters.AddWithValue(
                    "@ComplaintStatus",
                    NewStatus);

                command.Parameters.AddWithValue(
                    "@ResolutionNotes",
                    string.IsNullOrWhiteSpace(ResolutionNotes)
                        ? DBNull.Value
                        : ResolutionNotes);

                command.Parameters.AddWithValue(
                    "@AdminID",
                    adminId);

                command.Parameters.AddWithValue(
                    "@ComplaintID",
                    ComplaintID);

                int affectedRows =
                    await command.ExecuteNonQueryAsync();

                if (affectedRows == 0)
                {
                    ErrorMessage = "Complaint not found.";
                    return RedirectToPage();
                }

                SuccessMessage =
                    "Complaint updated successfully.";

                return RedirectToPage();
            }
            catch (SqliteException ex)
            {
                _logger.LogError(
                    ex,
                    "Database error updating complaint {ComplaintID}.",
                    ComplaintID);

                ErrorMessage =
                    "Unable to update the complaint. Please try again.";

                return RedirectToPage();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unexpected error updating complaint {ComplaintID}.",
                    ComplaintID);

                ErrorMessage =
                    "An unexpected error occurred while updating the complaint.";

                return RedirectToPage();
            }
        }

        // Complaint record model
        public class ComplaintRecord
        {
            public long ComplaintID { get; set; }

            public long AssignmentID { get; set; }

            public string RaisedByType { get; set; } = "";

            public string RaisedByName { get; set; } = "";

            public string Description { get; set; } = "";

            public string ComplaintStatus { get; set; } = "";

            public string DateRaised { get; set; } = "";

            public string? ResolvedDate { get; set; }

            public string ResolutionNotes { get; set; } = "";

            public long? HandledByAdminID { get; set; }

            public string ProjectTitle { get; set; } = "";
        }
    }
}
