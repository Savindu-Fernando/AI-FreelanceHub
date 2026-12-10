using Microsoft.Data.Sqlite;

namespace AI_FreelanceHub.Web.Repositories;

public partial class ProposalRepository
{
    private const string ClientProjectOwnership = @" FROM Project p
        JOIN Client c ON c.ClientID=p.ClientID
        JOIN UserAccount u ON u.UserID=c.UserID
        WHERE p.ProjectID=@ProjectID AND c.UserID=@UserID
          AND u.UserRole='Client' AND u.IsActive=1";
    private const string ReviewEligibility = @" AND c.AccountStatus='Active'
        AND p.ProjectStatus='Open' AND DATE(p.Deadline)>=DATE('now')
        AND NOT EXISTS(SELECT 1 FROM Assignment a WHERE a.ProjectID=p.ProjectID)
        AND NOT EXISTS(SELECT 1 FROM Proposal x WHERE x.ProjectID=p.ProjectID AND x.ProposalStatus='Accepted')";
    private const string ApplicantEligibility = @" EXISTS(SELECT 1 FROM vw_FreelancerDashboardSummary s
        JOIN UserAccount fu ON fu.UserID=s.UserID
        WHERE s.FreelancerID=pr.FreelancerID AND s.AccountStatus='Active'
          AND s.IsProfileComplete=1 AND fu.IsActive=1 AND fu.UserRole='Freelancer')";

    public async Task<ClientProposalProject?> GetClientProposalProjectAsync(int userId, int projectId)
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = @"SELECT p.ProjectID,p.Title,p.Budget,p.Deadline,p.ProjectStatus,
            CASE WHEN c.AccountStatus='Active' AND p.ProjectStatus='Open' AND DATE(p.Deadline)>=DATE('now')
              AND NOT EXISTS(SELECT 1 FROM Assignment a WHERE a.ProjectID=p.ProjectID)
              AND NOT EXISTS(SELECT 1 FROM Proposal x WHERE x.ProjectID=p.ProjectID AND x.ProposalStatus='Accepted')
            THEN 1 ELSE 0 END" + ClientProjectOwnership;
        command.Parameters.AddWithValue("@UserID",userId);
        command.Parameters.AddWithValue("@ProjectID",projectId);
        ClientProposalProject project;
        using(var reader=await command.ExecuteReaderAsync())
        {
            if(!await reader.ReadAsync()) return null;
            project=new ClientProposalProject(reader.GetInt32(0),reader.GetString(1),reader.GetDecimal(2),reader.GetString(3),reader.GetString(4),reader.GetInt32(5)==1);
        }
        command.CommandText = @"SELECT pr.ProposalID, f.FirstName || ' ' || f.LastName, f.Country,
            f.HourlyRate, COALESCE(f.Bio,''), pr.BidAmount, pr.EstimatedDays, COALESCE(pr.CoverLetter,''),
            pr.SubmittedDate, pr.ProposalStatus,
            COALESCE((SELECT GROUP_CONCAT(k.SkillName || ' (' || fs.ProficiencyLevel || ', ' || fs.YearsExperience || ' yrs)', char(10))
                FROM FreelancerSkill fs JOIN AISkill k ON k.SkillID=fs.SkillID WHERE fs.FreelancerID=f.FreelancerID),''),
            CASE WHEN " + ApplicantEligibility + @" THEN 1 ELSE 0 END,
            (SELECT AVG(v.Rating)
             FROM vw_FreelancerClientReviews v
             WHERE v.FreelancerID = f.FreelancerID),
            (SELECT COUNT(*)
             FROM vw_FreelancerClientReviews v
             WHERE v.FreelancerID = f.FreelancerID)
            FROM Proposal pr JOIN Freelancer f ON f.FreelancerID=pr.FreelancerID
            WHERE pr.ProjectID IN (SELECT p.ProjectID" + ClientProjectOwnership + @")
            ORDER BY CASE pr.ProposalStatus WHEN 'Accepted' THEN 0 WHEN 'Pending' THEN 1 ELSE 2 END, pr.SubmittedDate DESC,pr.ProposalID DESC;";
        using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                project.Proposals.Add(new ClientApplicant(
                    reader.GetInt32(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.GetDecimal(3),
                    reader.GetString(4),
                    reader.GetDecimal(5),
                    reader.GetInt32(6),
                    reader.GetString(7),
                    reader.GetString(8),
                    reader.GetString(9),
                    reader.GetString(10),
                    reader.GetInt32(11) == 1)
                {
                    AverageRating = reader.IsDBNull(12) ? null : reader.GetDouble(12),
                    ReviewCount = reader.GetInt32(13)
                });
            }
        }
        return project;
    }

    // Application-level stored procedure equivalent: accept a proposal and create its assignment atomically.
    public async Task<bool> AcceptClientProposalAsync(int userId,int projectId,int proposalId,decimal expectedBid,int expectedDays,string expectedLetter)
    {
        using var connection=new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        using var transaction=connection.BeginTransaction();
        using var command=connection.CreateCommand();
        command.Transaction=transaction;
        command.CommandText=@"UPDATE Proposal AS pr SET ProposalStatus='Accepted'
            WHERE pr.ProposalID=@ProposalID AND pr.ProjectID=@ProjectID AND pr.ProposalStatus='Pending'
              AND pr.BidAmount=@ExpectedBid AND pr.EstimatedDays=@ExpectedDays AND REPLACE(REPLACE(COALESCE(pr.CoverLetter,''),char(13)||char(10),char(10)),char(13),char(10))=@ExpectedLetter
              AND pr.ProjectID IN (SELECT p.ProjectID" + ClientProjectOwnership + ReviewEligibility + ") AND " + ApplicantEligibility + ";";
        command.Parameters.AddWithValue("@UserID",userId);
        command.Parameters.AddWithValue("@ProjectID",projectId);
        command.Parameters.AddWithValue("@ProposalID",proposalId);
        command.Parameters.AddWithValue("@ExpectedBid",expectedBid);
        command.Parameters.AddWithValue("@ExpectedDays",expectedDays);
        command.Parameters.AddWithValue("@ExpectedLetter",(expectedLetter ?? "").Replace("\r\n","\n").Replace("\r","\n"));
        if(await command.ExecuteNonQueryAsync()!=1) { transaction.Rollback(); return false; }
        command.Parameters.Clear();
        command.CommandText=@"INSERT INTO Assignment(ProjectID,FreelancerID,ProposalID,StartDate,EndDate,AgreedAmount,AssignmentStatus)
            SELECT ProjectID,FreelancerID,ProposalID,DATE('now'),NULL,BidAmount,'Active'
            FROM Proposal WHERE ProposalID=@ProposalID AND ProjectID=@ProjectID AND ProposalStatus='Accepted';";
        command.Parameters.AddWithValue("@ProposalID",proposalId);
        command.Parameters.AddWithValue("@ProjectID",projectId);
        if(await command.ExecuteNonQueryAsync()!=1) { transaction.Rollback(); return false; }
        // Verify both triggers ran before committing.
        command.Parameters.Clear();
        command.CommandText=@"SELECT COUNT(*) FROM Project p WHERE p.ProjectID=@ProjectID AND p.ProjectStatus='Assigned'
            AND NOT EXISTS(SELECT 1 FROM Proposal pr WHERE pr.ProjectID=p.ProjectID AND pr.ProposalStatus='Pending');";
        command.Parameters.AddWithValue("@ProjectID",projectId);
        if(Convert.ToInt32(await command.ExecuteScalarAsync())!=1) { transaction.Rollback(); return false; }
        transaction.Commit();
        return true;
    }

    public async Task<bool> RejectClientProposalAsync(int userId,int projectId,int proposalId)
    {
        using var connection=new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        using var command=connection.CreateCommand();
        command.CommandText=@"UPDATE Proposal SET ProposalStatus='Rejected' WHERE ProposalID=@ProposalID
            AND ProjectID=@ProjectID AND ProposalStatus='Pending' AND ProjectID IN (SELECT p.ProjectID" + ClientProjectOwnership + ReviewEligibility + ");";
        command.Parameters.AddWithValue("@UserID",userId);
        command.Parameters.AddWithValue("@ProjectID",projectId);
        command.Parameters.AddWithValue("@ProposalID",proposalId);
        return await command.ExecuteNonQueryAsync()==1;
    }
}

public record ClientProposalProject(int ProjectID,string Title,decimal Budget,string Deadline,string ProjectStatus,bool CanReview)
{
    public List<ClientApplicant> Proposals { get; } = new();
}
public record ClientApplicant(int ProposalID,string Name,string Country,decimal HourlyRate,string Bio,decimal BidAmount,int EstimatedDays,string CoverLetter,string SubmittedDate,string ProposalStatus,string Skills,bool CanAccept)
{
    public double? AverageRating { get; init; }
    public int ReviewCount { get; init; }
}
