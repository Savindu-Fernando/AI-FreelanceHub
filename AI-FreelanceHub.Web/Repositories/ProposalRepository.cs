using Microsoft.Data.Sqlite;

namespace AI_FreelanceHub.Web.Repositories;

public partial class ProposalRepository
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
    private const string ManageEligibility = @"pr.ProposalStatus='Pending'
        AND s.AccountStatus='Active' AND s.IsProfileComplete=1
        AND p.ProjectStatus='Open' AND DATE(p.Deadline)>=DATE('now')";
    private const string OwnedRows = @" FROM Proposal pr
        JOIN Project p ON p.ProjectID=pr.ProjectID
        JOIN Client c ON c.ClientID=p.ClientID
        JOIN vw_FreelancerDashboardSummary s ON s.FreelancerID=pr.FreelancerID
        JOIN UserAccount u ON u.UserID=s.UserID
        WHERE s.UserID=@UserID AND u.IsActive=1 AND u.UserRole='Freelancer'";

    public async Task<List<OwnedProposal>> GetMyProposalsAsync(int userId, int? proposalId = null)
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = @"SELECT pr.ProposalID,p.ProjectID,p.Title,c.OrganizationName,
            p.Budget,p.Deadline,p.ProjectStatus,pr.BidAmount,pr.EstimatedDays,
            COALESCE(pr.CoverLetter,''),pr.SubmittedDate,pr.ProposalStatus,
            CASE WHEN " + ManageEligibility + " THEN 1 ELSE 0 END " + OwnedRows
            + (proposalId.HasValue ? " AND pr.ProposalID=@ID" : "")
            + " ORDER BY pr.SubmittedDate DESC,pr.ProposalID DESC;";
        command.Parameters.AddWithValue("@UserID",userId);
        if (proposalId.HasValue) command.Parameters.AddWithValue("@ID",proposalId.Value);
        using var reader = await command.ExecuteReaderAsync();
        var rows = new List<OwnedProposal>();
        while (await reader.ReadAsync()) rows.Add(new OwnedProposal(reader.GetInt32(0),reader.GetInt32(1),
            reader.GetString(2),reader.GetString(3),reader.GetDecimal(4),reader.GetString(5),
            reader.GetString(6),reader.GetDecimal(7),reader.GetInt32(8),reader.GetString(9),
            reader.GetString(10),reader.GetString(11),reader.GetInt32(12)==1));
        return rows;
    }

    public async Task<bool> UpdateProposalAsync(int userId,int proposalId,decimal bid,int days,string letter)
    {
        if (proposalId<=0 || bid<=0 || bid>999999999 || decimal.Round(bid,2)!=bid || days<1 || days>3650 || string.IsNullOrWhiteSpace(letter) || letter.Trim().Length>5000) return false;
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE Proposal SET BidAmount=@Bid,EstimatedDays=@Days,CoverLetter=@Letter WHERE ProposalID IN (SELECT pr.ProposalID" + OwnedRows + " AND pr.ProposalID=@ID AND " + ManageEligibility + ");";
        command.Parameters.AddWithValue("@UserID",userId);
        command.Parameters.AddWithValue("@ID",proposalId);
        command.Parameters.AddWithValue("@Bid",bid);
        command.Parameters.AddWithValue("@Days",days);
        command.Parameters.AddWithValue("@Letter",letter.Trim());
        return await command.ExecuteNonQueryAsync()==1;
    }

    public async Task<bool> WithdrawProposalAsync(int userId,int proposalId)
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE Proposal SET ProposalStatus='Withdrawn' WHERE ProposalID IN (SELECT pr.ProposalID" + OwnedRows + " AND pr.ProposalID=@ID AND " + ManageEligibility + ");";
        command.Parameters.AddWithValue("@UserID",userId);
        command.Parameters.AddWithValue("@ID",proposalId);
        return await command.ExecuteNonQueryAsync()==1;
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

public record OwnedProposal(int ProposalID,int ProjectID,string Title,string OrganizationName,decimal Budget,string Deadline,string ProjectStatus,decimal BidAmount,int EstimatedDays,string CoverLetter,string SubmittedDate,string ProposalStatus,bool CanManage);
