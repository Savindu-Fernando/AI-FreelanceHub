using Microsoft.Data.Sqlite;

namespace AI_FreelanceHub.Web.Repositories;

public class ProposalRepository
{
    private readonly string _connectionString;
    public ProposalRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Database connection string not found.");
    }

    public async Task<ProposalOpportunity?> GetOpportunityAsync(int userId, int projectId)
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = @"SELECT p.ProjectID, p.Title, p.Budget, p.Deadline,
            c.OrganizationName, COALESCE(s.AccountStatus,''), COALESCE(s.IsProfileComplete,0),
            EXISTS(SELECT 1 FROM Proposal pr WHERE pr.ProjectID=p.ProjectID AND pr.FreelancerID=s.FreelancerID),
            COALESCE((SELECT GROUP_CONCAT(k.SkillName, ', ') FROM ProjectRequirement r JOIN AISkill k ON k.SkillID=r.SkillID WHERE r.ProjectID=p.ProjectID),'')
            FROM Project p JOIN Client c ON c.ClientID=p.ClientID
            LEFT JOIN vw_FreelancerDashboardSummary s ON s.UserID=@UserID
                AND EXISTS(SELECT 1 FROM UserAccount u WHERE u.UserID=s.UserID AND u.IsActive=1 AND u.UserRole='Freelancer')
            WHERE p.ProjectID=@ProjectID AND p.ProjectStatus='Open' AND DATE(p.Deadline)>=DATE('now');";
        command.Parameters.AddWithValue("@UserID", userId);
        command.Parameters.AddWithValue("@ProjectID", projectId);
        using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null;
        return new ProposalOpportunity(reader.GetInt32(0), reader.GetString(1), reader.GetDecimal(2),
            reader.GetString(3), reader.GetString(4), reader.GetString(5), reader.GetInt32(6)==1,
            reader.GetInt32(7)==1, reader.GetString(8));
    }

    public async Task<bool> SubmitProposalAsync(int userId, int projectId, decimal bidAmount, int estimatedDays, string coverLetter)
    {
        if (projectId <= 0 || bidAmount <= 0 || bidAmount > 999999999 || decimal.Round(bidAmount,2)!=bidAmount || estimatedDays <= 0 || estimatedDays > 3650 || string.IsNullOrWhiteSpace(coverLetter) || coverLetter.Trim().Length > 5000)
            return false;
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        // A single atomic INSERT checks eligibility at the moment of submission.
        command.CommandText = @"INSERT INTO Proposal (ProjectID, FreelancerID, BidAmount, EstimatedDays, CoverLetter, ProposalStatus)
            SELECT p.ProjectID, s.FreelancerID, @Bid, @Days, @Letter, 'Pending'
            FROM Project p CROSS JOIN vw_FreelancerDashboardSummary s
            JOIN UserAccount u ON u.UserID=s.UserID
            WHERE p.ProjectID=@ProjectID AND p.ProjectStatus='Open' AND DATE(p.Deadline)>=DATE('now')
              AND s.UserID=@UserID AND s.AccountStatus='Active' AND s.IsProfileComplete=1
              AND u.UserRole='Freelancer' AND u.IsActive=1
              AND NOT EXISTS(SELECT 1 FROM Proposal pr WHERE pr.ProjectID=p.ProjectID AND pr.FreelancerID=s.FreelancerID);";
        command.Parameters.AddWithValue("@UserID", userId);
        command.Parameters.AddWithValue("@ProjectID", projectId);
        command.Parameters.AddWithValue("@Bid", bidAmount);
        command.Parameters.AddWithValue("@Days", estimatedDays);
        command.Parameters.AddWithValue("@Letter", coverLetter.Trim());
        return await command.ExecuteNonQueryAsync() == 1;
    }
}

public record ProposalOpportunity(int ProjectID, string Title, decimal Budget, string Deadline,
    string OrganizationName, string AccountStatus, bool IsProfileComplete, bool AlreadySubmitted, string Skills)
{
    public bool CanSubmit => AccountStatus == "Active" && IsProfileComplete && !AlreadySubmitted;
    public string EligibilityMessage => AlreadySubmitted ? "You have already submitted a proposal for this project."
        : AccountStatus == "Pending" ? "Your account must be approved before you can apply."
        : AccountStatus != "Active" ? "An active freelancer account is required."
        : !IsProfileComplete ? "Complete your freelancer profile before applying." : "";
}
