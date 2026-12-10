using System.Globalization;
using Microsoft.Data.Sqlite;

namespace AI_FreelanceHub.Web.Repositories;

public class ManagerRepository
{
    private readonly string _connectionString;

    public ManagerRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Database connection string not found.");
    }

    // Read-only connections protect operational records from reporting changes.
    private SqliteConnection CreateConnection()
    {
        var builder = new SqliteConnectionStringBuilder(_connectionString)
        {
            Mode = SqliteOpenMode.ReadOnly
        };

        return new SqliteConnection(builder.ToString());
    }

    public async Task<string?> GetActiveManagerNameAsync(int userId)
    {
        using var connection = CreateConnection();
        await connection.OpenAsync();

        using var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT m.FirstName || ' ' || m.LastName
            FROM Manager m
            JOIN UserAccount u ON u.UserID = m.UserID
            WHERE m.UserID = @UserID
              AND m.Status = 'Active'
              AND u.IsActive = 1
              AND u.UserRole = 'Manager';";

        command.Parameters.AddWithValue("@UserID", userId);
        return (await command.ExecuteScalarAsync()) as string;
    }

    public async Task<ManagerOverview> GetOverviewAsync()
    {
        using var connection = CreateConnection();
        await connection.OpenAsync();

        using var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT
                (SELECT COUNT(*) FROM Project),
                (SELECT COUNT(*) FROM Project WHERE ProjectStatus = 'Completed'),
                (SELECT COUNT(*) FROM Project WHERE ProjectStatus IN ('Assigned', 'In Progress')),
                (SELECT COUNT(*) FROM Freelancer),
                (SELECT COUNT(*) FROM Client),
                (SELECT COUNT(*) FROM AIService),
                (SELECT COUNT(*) FROM Proposal),
                (SELECT COUNT(*) FROM Complaint WHERE ComplaintStatus IN ('Open', 'Under Review')),
                (SELECT COALESCE(SUM(Amount), 0) FROM Payment WHERE PaymentStatus = 'Paid'),
                (SELECT COALESCE(SUM(PlatformFee), 0) FROM Payment WHERE PaymentStatus = 'Paid'),
                (SELECT COALESCE(SUM(Amount), 0) FROM Payment WHERE PaymentStatus = 'Pending');";

        using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();

        return new ManagerOverview(
            reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2),
            reader.GetInt32(3), reader.GetInt32(4), reader.GetInt32(5),
            reader.GetInt32(6), reader.GetInt32(7), reader.GetDecimal(8),
            reader.GetDecimal(9), reader.GetDecimal(10));
    }

    public async Task<List<ManagerTrend>> GetTrendsAsync(DateOnly endMonth)
    {
        using var connection = CreateConnection();
        await connection.OpenAsync();

        using var command = connection.CreateCommand();
        // Generate every month, including months without activity.
        command.CommandText = @"
            WITH RECURSIVE months(month) AS (
                SELECT date(@EndMonth, '-11 months')
                UNION ALL
                SELECT date(month, '+1 month') FROM months
                WHERE month < date(@EndMonth)
            ),
            projects AS (
                SELECT strftime('%Y-%m', PostedDate) AS period, COUNT(*) AS total
                FROM Project GROUP BY period
            ),
            payments AS (
                SELECT strftime('%Y-%m', PaymentDate) AS period,
                       SUM(Amount) AS gross, SUM(PlatformFee) AS revenue
                FROM Payment WHERE PaymentStatus = 'Paid'
                GROUP BY period
            )
            SELECT strftime('%Y-%m', m.month), COALESCE(p.total, 0),
                   COALESCE(x.gross, 0), COALESCE(x.revenue, 0)
            FROM months m
            LEFT JOIN projects p ON p.period = strftime('%Y-%m', m.month)
            LEFT JOIN payments x ON x.period = strftime('%Y-%m', m.month)
            ORDER BY m.month;";

        command.Parameters.AddWithValue("@EndMonth", endMonth.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        using var reader = await command.ExecuteReaderAsync();
        var trends = new List<ManagerTrend>();

        while (await reader.ReadAsync())
        {
            trends.Add(new ManagerTrend(reader.GetString(0), reader.GetInt32(1),
                reader.GetDecimal(2), reader.GetDecimal(3)));
        }

        return trends;
    }

    public async Task<List<ManagerActivity>> GetActivityAsync()
    {
        using var connection = CreateConnection();
        await connection.OpenAsync();

        using var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT EventType, Description, EventDate, Status FROM (
                SELECT 'Project posted' AS EventType, Title AS Description,
                       PostedDate AS EventDate, ProjectStatus AS Status FROM Project
                UNION ALL
                SELECT 'Proposal submitted', p.Title, pr.SubmittedDate, pr.ProposalStatus
                FROM Proposal pr JOIN Project p ON p.ProjectID = pr.ProjectID
                UNION ALL
                SELECT 'Payment recorded', p.Title, x.PaymentDate, x.PaymentStatus
                FROM Payment x JOIN Assignment a ON a.AssignmentID = x.AssignmentID
                JOIN Project p ON p.ProjectID = a.ProjectID
                UNION ALL
                SELECT 'Complaint raised', p.Title, c.DateRaised, c.ComplaintStatus
                FROM Complaint c JOIN Assignment a ON a.AssignmentID = c.AssignmentID
                JOIN Project p ON p.ProjectID = a.ProjectID
                UNION ALL
                SELECT 'Review submitted', p.Title, r.ReviewDate, CAST(r.Rating AS TEXT) || '/5'
                FROM Review r JOIN Assignment a ON a.AssignmentID = r.AssignmentID
                JOIN Project p ON p.ProjectID = a.ProjectID
                UNION ALL
                SELECT 'Client joined', OrganizationName, JoinDate, AccountStatus FROM Client
                UNION ALL
                SELECT 'Freelancer joined', FirstName || ' ' || LastName, JoinDate, AccountStatus FROM Freelancer
            ) ORDER BY datetime(EventDate) DESC, EventType, Description LIMIT 12;";

        using var reader = await command.ExecuteReaderAsync();
        var activities = new List<ManagerActivity>();

        while (await reader.ReadAsync())
        {
            activities.Add(new ManagerActivity(reader.GetString(0), reader.GetString(1),
                reader.GetString(2), reader.GetString(3)));
        }

        return activities;
    }

    public static bool IsReportType(string type)
    {
        return type is "projects" or "freelancers" or "clients" or "services" or "payments";
    }

    public async Task<ManagerReport> GenerateReportAsync(string type, string? from, string? to)
    {
        // Only fixed SQL statements are selected. User input is never part of SQL text.
        var definition = type switch
        {
            "projects" => new ReportDefinition("Project report", "Filter by posted date. Proposal and paid totals are lifetime values for each project.",
                new[] { "ID", "Project", "Client", "Posted date", "Deadline", "Status", "Budget (LKR)", "Proposals", "Paid (LKR)" }, @"
                SELECT p.ProjectID, p.Title, c.OrganizationName, p.PostedDate, p.Deadline,
                       p.ProjectStatus, p.Budget,
                       (SELECT COUNT(*) FROM Proposal pr WHERE pr.ProjectID = p.ProjectID),
                       COALESCE((SELECT SUM(x.Amount) FROM Payment x JOIN Assignment a
                           ON a.AssignmentID = x.AssignmentID WHERE a.ProjectID = p.ProjectID
                           AND x.PaymentStatus = 'Paid'), 0)
                FROM Project p JOIN Client c ON c.ClientID = p.ClientID
                WHERE (@From IS NULL OR date(p.PostedDate) >= @From)
                  AND (@To IS NULL OR date(p.PostedDate) <= @To)
                ORDER BY p.PostedDate DESC, p.ProjectID DESC;"),
            "freelancers" => new ReportDefinition("Freelancer report", "Filter by join date. Skills, completed assignments and paid net earnings are lifetime totals.",
                new[] { "ID", "Freelancer", "Country", "Joined", "Status", "Hourly rate (LKR)", "Skills", "Completed", "Paid net (LKR)" }, @"
                SELECT f.FreelancerID, f.FirstName || ' ' || f.LastName, f.Country, f.JoinDate,
                       f.AccountStatus, f.HourlyRate,
                       (SELECT COUNT(*) FROM FreelancerSkill fs WHERE fs.FreelancerID = f.FreelancerID),
                       (SELECT COUNT(*) FROM Assignment a WHERE a.FreelancerID = f.FreelancerID AND a.AssignmentStatus = 'Completed'),
                       COALESCE((SELECT SUM(x.Amount - x.PlatformFee) FROM Payment x JOIN Assignment a
                           ON a.AssignmentID = x.AssignmentID WHERE a.FreelancerID = f.FreelancerID
                           AND x.PaymentStatus = 'Paid'), 0)
                FROM Freelancer f
                WHERE (@From IS NULL OR date(f.JoinDate) >= @From)
                  AND (@To IS NULL OR date(f.JoinDate) <= @To)
                ORDER BY f.JoinDate DESC, f.FreelancerID DESC;"),
            "clients" => new ReportDefinition("Client report", "Filter by join date. Project counts and paid spending are lifetime totals.",
                new[] { "ID", "Organization", "Country", "Joined", "Status", "Projects", "Completed", "Paid spending (LKR)" }, @"
                SELECT c.ClientID, c.OrganizationName, c.Country, c.JoinDate, c.AccountStatus,
                       (SELECT COUNT(*) FROM Project p WHERE p.ClientID = c.ClientID),
                       (SELECT COUNT(*) FROM Project p WHERE p.ClientID = c.ClientID AND p.ProjectStatus = 'Completed'),
                       COALESCE((SELECT SUM(x.Amount) FROM Payment x JOIN Assignment a ON a.AssignmentID = x.AssignmentID
                           JOIN Project p ON p.ProjectID = a.ProjectID WHERE p.ClientID = c.ClientID
                           AND x.PaymentStatus = 'Paid'), 0)
                FROM Client c
                WHERE (@From IS NULL OR date(c.JoinDate) >= @From)
                  AND (@To IS NULL OR date(c.JoinDate) <= @To)
                ORDER BY c.JoinDate DESC, c.ClientID DESC;"),
            "services" => new ReportDefinition("AI service report", "Current catalogue and freelancer service listings. The schema has no service creation date or service-specific sales records.",
                new[] { "ID", "Service", "Category", "Base price (LKR)", "Freelancer listings", "Average custom rate (LKR)" }, @"
                SELECT s.ServiceID, s.ServiceName, c.CategoryName, s.BasePrice,
                       COUNT(fs.FreelancerID), ROUND(AVG(fs.CustomRate), 2)
                FROM AIService s JOIN AISkillCategory c ON c.CategoryID = s.CategoryID
                LEFT JOIN FreelancerService fs ON fs.ServiceID = s.ServiceID
                GROUP BY s.ServiceID, s.ServiceName, c.CategoryName, s.BasePrice
                ORDER BY s.ServiceName;"),
            "payments" => new ReportDefinition("Payment report", "Filter by recorded payment date. All statuses are shown; only Paid rows contribute to the paid totals.",
                new[] { "ID", "Project", "Client", "Freelancer", "Recorded date", "Method", "Status", "Gross (LKR)", "Fee (LKR)", "Net (LKR)" }, @"
                SELECT x.PaymentID, p.Title, c.OrganizationName, f.FirstName || ' ' || f.LastName,
                       x.PaymentDate, x.PaymentMethod, x.PaymentStatus, x.Amount, x.PlatformFee,
                       ROUND(x.Amount - x.PlatformFee, 2)
                FROM Payment x JOIN Assignment a ON a.AssignmentID = x.AssignmentID
                JOIN Project p ON p.ProjectID = a.ProjectID
                JOIN Client c ON c.ClientID = p.ClientID
                JOIN Freelancer f ON f.FreelancerID = a.FreelancerID
                WHERE (@From IS NULL OR date(x.PaymentDate) >= @From)
                  AND (@To IS NULL OR date(x.PaymentDate) <= @To)
                ORDER BY x.PaymentDate DESC, x.PaymentID DESC;"),
            _ => throw new ArgumentException("Invalid report type.", nameof(type))
        };

        using var connection = CreateConnection();
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = definition.Sql;

        if (type != "services")
        {
            command.Parameters.AddWithValue("@From", (object?)from ?? DBNull.Value);
            command.Parameters.AddWithValue("@To", (object?)to ?? DBNull.Value);
        }

        using var reader = await command.ExecuteReaderAsync();
        var rows = new List<string[]>();
        decimal gross = 0, fees = 0;

        while (await reader.ReadAsync())
        {
            var row = new string[reader.FieldCount];
            for (int i = 0; i < row.Length; i++)
            {
                row[i] = reader.IsDBNull(i) ? "—" :
                    definition.Columns[i].EndsWith("(LKR)", StringComparison.Ordinal)
                        ? reader.GetDecimal(i).ToString("0.00", CultureInfo.InvariantCulture)
                        : Convert.ToString(reader.GetValue(i), CultureInfo.InvariantCulture) ?? "";
            }

            if (type == "payments" && reader.GetString(6) == "Paid")
            {
                gross += reader.GetDecimal(7);
                fees += reader.GetDecimal(8);
            }

            rows.Add(row);
        }

        return new ManagerReport(definition.Title, definition.Description, definition.Columns, rows, gross, fees);
    }

    private record ReportDefinition(string Title, string Description, string[] Columns, string Sql);
}

public record ManagerOverview(int Projects, int Completed, int InProgress, int Freelancers,
    int Clients, int Services, int Proposals, int OpenComplaints, decimal GrossPaid,
    decimal Revenue, decimal PendingPayments);

public record ManagerTrend(string Month, int Projects, decimal Gross, decimal Revenue);
public record ManagerActivity(string Type, string Description, string Date, string Status);
public record ManagerReport(string Title, string Description, string[] Columns,
    List<string[]> Rows, decimal GrossPaid, decimal Fees);
