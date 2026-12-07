using Microsoft.Data.Sqlite;

namespace AI_FreelanceHub.Web.Repositories;

public class AssignmentRepository
{
    private readonly string _connectionString;
    public AssignmentRepository(IConfiguration configuration) => _connectionString =
        configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Missing database connection string.");

    private const string Joins = @" FROM Assignment a
        JOIN Project p ON p.ProjectID=a.ProjectID
        JOIN Proposal pr ON pr.ProposalID=a.ProposalID AND pr.ProjectID=p.ProjectID AND pr.FreelancerID=a.FreelancerID
        JOIN Freelancer f ON f.FreelancerID=a.FreelancerID
        JOIN Client c ON c.ClientID=p.ClientID
        JOIN UserAccount fu ON fu.UserID=f.UserID
        JOIN UserAccount cu ON cu.UserID=c.UserID
        LEFT JOIN AssignmentCompletionRequest r ON r.AssignmentID=a.AssignmentID ";
    private const string FreelancerOwner = "f.UserID=@UserID AND fu.UserRole='Freelancer' AND fu.IsActive=1";
    private const string ClientOwner = "c.UserID=@UserID AND cu.UserRole='Client' AND cu.IsActive=1";
    private const string ActiveFreelancer = " AND f.AccountStatus='Active'";
    private const string ActiveClient = " AND c.AccountStatus='Active'";
    private const string ActiveAssignment = " AND a.AssignmentStatus='Active' AND pr.ProposalStatus='Accepted'";

    public Task<List<AssignmentItem>> GetFreelancerAssignmentsAsync(int userId, int? assignmentId=null)
        => LoadAsync(userId, false, assignmentId, null);
    public async Task<AssignmentItem?> GetClientAssignmentAsync(int userId,int projectId)
        => (await LoadAsync(userId,true,null,projectId)).SingleOrDefault();

    private async Task<List<AssignmentItem>> LoadAsync(int userId,bool client,int? assignmentId,int? projectId)
    {
        using var connection=new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        using var command=connection.CreateCommand();
        command.CommandText=@"SELECT a.AssignmentID,p.ProjectID,p.Title,COALESCE(p.Description,''),c.OrganizationName,c.ContactPerson,
            f.FirstName || ' ' || f.LastName,a.AgreedAmount,pr.EstimatedDays,p.Deadline,a.StartDate,COALESCE(a.EndDate,''),
            a.AssignmentStatus,p.ProjectStatus,COALESCE(pr.CoverLetter,''),
            COALESCE((SELECT GROUP_CONCAT(k.SkillName || ' - ' || q.RequiredLevel || CASE WHEN COALESCE(q.Notes,'')<>'' THEN ': ' || q.Notes ELSE '' END,char(10))
              FROM ProjectRequirement q JOIN AISkill k ON k.SkillID=q.SkillID WHERE q.ProjectID=p.ProjectID),''),
            COALESCE(r.RequestedDate,''),COALESCE(r.DeliveryNotes,''),COALESCE(r.ConfirmedDate,''),
            CASE WHEN f.AccountStatus='Active' AND fu.IsActive=1 AND fu.UserRole='Freelancer' AND a.AssignmentStatus='Active' AND pr.ProposalStatus='Accepted' THEN 1 ELSE 0 END,
            CASE WHEN c.AccountStatus='Active' AND cu.IsActive=1 AND cu.UserRole='Client' AND a.AssignmentStatus='Active' AND pr.ProposalStatus='Accepted' THEN 1 ELSE 0 END"
            + Joins + " WHERE " + (client ? ClientOwner : FreelancerOwner)
            + (assignmentId.HasValue ? " AND a.AssignmentID=@ID" : "")
            + (projectId.HasValue ? " AND p.ProjectID=@ProjectID" : "") + " ORDER BY a.AssignmentID DESC;";
        command.Parameters.AddWithValue("@UserID",userId);
        if(assignmentId.HasValue) command.Parameters.AddWithValue("@ID",assignmentId.Value);
        if(projectId.HasValue) command.Parameters.AddWithValue("@ProjectID",projectId.Value);
        using var reader=await command.ExecuteReaderAsync();
        var rows=new List<AssignmentItem>();
        while(await reader.ReadAsync()) rows.Add(new AssignmentItem(reader.GetInt32(0),reader.GetInt32(1),reader.GetString(2),reader.GetString(3),reader.GetString(4),reader.GetString(5),reader.GetString(6),reader.GetDecimal(7),reader.GetInt32(8),reader.GetString(9),reader.GetString(10),reader.GetString(11),reader.GetString(12),reader.GetString(13),reader.GetString(14),reader.GetString(15),reader.GetString(16),reader.GetString(17),reader.GetString(18),reader.GetInt32(19)==1,reader.GetInt32(20)==1));
        return rows;
    }

    public async Task<bool> StartWorkAsync(int userId,int assignmentId)
    {
        using var connection=new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        using var command=connection.CreateCommand();
        command.CommandText="UPDATE Project SET ProjectStatus='In Progress' WHERE ProjectID IN (SELECT p.ProjectID" + Joins + " WHERE " + FreelancerOwner + ActiveFreelancer + ActiveAssignment + " AND a.AssignmentID=@ID AND p.ProjectStatus='Assigned' AND r.AssignmentID IS NULL);";
        command.Parameters.AddWithValue("@UserID",userId);
        command.Parameters.AddWithValue("@ID",assignmentId);
        return await command.ExecuteNonQueryAsync()==1;
    }

    public async Task<bool> RequestCompletionAsync(int userId,int assignmentId,string notes)
    {
        if(string.IsNullOrWhiteSpace(notes) || notes.Trim().Length>5000) return false;
        using var connection=new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        using var command=connection.CreateCommand();
        command.CommandText="INSERT INTO AssignmentCompletionRequest(AssignmentID,DeliveryNotes) SELECT a.AssignmentID,@Notes" + Joins + " WHERE " + FreelancerOwner + ActiveFreelancer + ActiveAssignment + " AND a.AssignmentID=@ID AND p.ProjectStatus='In Progress' AND r.AssignmentID IS NULL;";
        command.Parameters.AddWithValue("@UserID",userId);
        command.Parameters.AddWithValue("@ID",assignmentId);
        command.Parameters.AddWithValue("@Notes",notes.Trim());
        return await command.ExecuteNonQueryAsync()==1;
    }

    public async Task<bool> ConfirmCompletionAsync(int userId,int projectId)
    {
        using var connection=new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        using var transaction=connection.BeginTransaction();
        using var command=connection.CreateCommand();
        command.Transaction=transaction;
        command.CommandText="SELECT a.AssignmentID" + Joins + " WHERE " + ClientOwner + ActiveClient + ActiveAssignment + " AND p.ProjectID=@ProjectID AND p.ProjectStatus='In Progress' AND r.AssignmentID IS NOT NULL AND r.ConfirmedDate IS NULL;";
        command.Parameters.AddWithValue("@UserID",userId);
        command.Parameters.AddWithValue("@ProjectID",projectId);
        var id=await command.ExecuteScalarAsync();
        if(id==null || id==DBNull.Value) return false;
        command.Parameters.Clear();
        command.Parameters.AddWithValue("@ID",Convert.ToInt32(id));
        command.CommandText="UPDATE Assignment SET AssignmentStatus='Completed',EndDate=MAX(DATE('now'),StartDate) WHERE AssignmentID=@ID AND AssignmentStatus='Active';";
        if(await command.ExecuteNonQueryAsync()!=1) return false;
        command.CommandText="UPDATE Project SET ProjectStatus='Completed' WHERE ProjectID=(SELECT ProjectID FROM Assignment WHERE AssignmentID=@ID) AND ProjectStatus='In Progress';";
        if(await command.ExecuteNonQueryAsync()!=1) return false;
        command.CommandText="UPDATE AssignmentCompletionRequest SET ConfirmedDate=CURRENT_TIMESTAMP WHERE AssignmentID=@ID AND ConfirmedDate IS NULL;";
        if(await command.ExecuteNonQueryAsync()!=1) return false;
        transaction.Commit();
        return true;
    }
}

public record AssignmentItem(int AssignmentID,int ProjectID,string Title,string Description,string OrganizationName,string ContactPerson,string FreelancerName,decimal AgreedAmount,int EstimatedDays,string Deadline,string StartDate,string EndDate,string AssignmentStatus,string ProjectStatus,string CoverLetter,string Skills,string RequestedDate,string DeliveryNotes,string ConfirmedDate,bool FreelancerCanAct,bool ClientCanAct)
{
    public bool AwaitingReview => AssignmentStatus=="Active" && ProjectStatus=="In Progress" && RequestedDate!="" && ConfirmedDate=="";
    public string DisplayStatus => AwaitingReview ? "Awaiting Review" : AssignmentStatus=="Terminated" ? "Terminated" : AssignmentStatus=="Completed" ? "Completed" : ProjectStatus;
    public bool CanStart => FreelancerCanAct && ProjectStatus=="Assigned" && RequestedDate=="";
    public bool CanRequest => FreelancerCanAct && ProjectStatus=="In Progress" && RequestedDate=="";
    public bool CanConfirm => ClientCanAct && AwaitingReview;
    public string StatusClass => DisplayStatus switch { "Completed"=>"status-open", "Terminated" or "Cancelled"=>"status-cancelled", "In Progress" or "Awaiting Review"=>"status-progress", _=>"status-neutral" };
}
