using Microsoft.Data.Sqlite;
namespace AI_FreelanceHub.Web.Repositories;

public class PaymentRepository
{
    private readonly string _connectionString;
    private readonly decimal _rate;
    public PaymentRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Missing connection string.");
        _rate = configuration.GetValue<decimal>("Payments:PlatformFeePercent", 0m);
        if (_rate < 0 || _rate > 100) throw new InvalidOperationException("Invalid platform fee percentage.");
    }
    private async Task<SqliteConnection> OpenAsync()
    {
        var c = new SqliteConnection(_connectionString);
        try {
            await c.OpenAsync();
            c.CreateFunction<double,double,double>("fn_CalculatePlatformFee", (amount, rate) => (double)decimal.Round((decimal)amount * (decimal)rate / 100m, 2, MidpointRounding.AwayFromZero), isDeterministic:true);
            c.CreateFunction<double,double,double>("fn_CalculateNetEarnings", (amount, fee) => (double)decimal.Round((decimal)amount - (decimal)fee, 2, MidpointRounding.AwayFromZero), isDeterministic:true);
            return c;
        } catch { c.Dispose(); throw; }
    }
    private const string Joins = @" FROM Assignment a JOIN Project p ON p.ProjectID=a.ProjectID
        JOIN Client c ON c.ClientID=p.ClientID JOIN Freelancer f ON f.FreelancerID=a.FreelancerID
        JOIN UserAccount cu ON cu.UserID=c.UserID JOIN UserAccount fu ON fu.UserID=f.UserID ";
    private const string ClientOwner = "c.UserID=@UserID AND cu.IsActive=1 AND cu.UserRole='Client'";
    private const string FreelancerOwner = "f.UserID=@UserID AND fu.IsActive=1 AND fu.UserRole='Freelancer'";
    private const string AdminOwner = "EXISTS (SELECT 1 FROM Admin ad JOIN UserAccount u ON u.UserID=ad.UserID WHERE ad.UserID=@UserID AND ad.Status='Active' AND u.IsActive=1 AND u.UserRole='Admin')";
    private const string Paid = "COALESCE((SELECT SUM(x.Amount) FROM Payment x WHERE x.AssignmentID=a.AssignmentID AND x.PaymentStatus='Paid'),0)";
    private const string Pending = "EXISTS(SELECT 1 FROM Payment x WHERE x.AssignmentID=a.AssignmentID AND x.PaymentStatus='Pending')";
    private const string Balance = "ROUND(MAX(0,a.AgreedAmount-" + Paid + "),2)";
    public async Task<List<PaymentDue>> GetDueAsync(int userId)
    {
        using var c=await OpenAsync(); using var cmd=c.CreateCommand();
        cmd.CommandText="SELECT a.AssignmentID,p.ProjectID,p.Title,f.FirstName||' '||f.LastName,"+Balance+",fn_CalculatePlatformFee("+Balance+",@Rate), CASE WHEN c.AccountStatus='Active' THEN 1 ELSE 0 END"+Joins+" WHERE "+ClientOwner+" AND a.AssignmentStatus='Completed' AND p.ProjectStatus='Completed' AND NOT "+Pending+" AND "+Balance+">0 ORDER BY a.AssignmentID DESC;";
        cmd.Parameters.AddWithValue("@UserID",userId);cmd.Parameters.AddWithValue("@Rate",(double)_rate);
        using var r=await cmd.ExecuteReaderAsync();var rows=new List<PaymentDue>();
        while(await r.ReadAsync()) rows.Add(new(r.GetInt32(0),r.GetInt32(1),r.GetString(2),r.GetString(3),r.GetDecimal(4),r.GetDecimal(5),r.GetInt32(6)==1));return rows;
    }
    public async Task<List<MarketplacePayment>> GetHistoryAsync(int userId,string role,int? id=null)
    {
        using var c=await OpenAsync();using var cmd=c.CreateCommand();
        var owner=role switch { "Client"=>ClientOwner,"Freelancer"=>FreelancerOwner,"Admin"=>AdminOwner,_=>throw new ArgumentException("Invalid role") };
        cmd.CommandText=@"SELECT x.PaymentID,a.AssignmentID,p.Title,c.OrganizationName,f.FirstName||' '||f.LastName,x.Amount,x.PlatformFee,fn_CalculateNetEarnings(x.Amount,x.PlatformFee),x.PaymentDate,x.PaymentMethod,x.PaymentStatus"+Joins+" JOIN Payment x ON x.AssignmentID=a.AssignmentID WHERE "+owner+(id.HasValue?" AND x.PaymentID=@ID":"")+" ORDER BY x.PaymentDate DESC,x.PaymentID DESC;";
        cmd.Parameters.AddWithValue("@UserID",userId);if(id.HasValue)cmd.Parameters.AddWithValue("@ID",id.Value);
        using var r=await cmd.ExecuteReaderAsync();var rows=new List<MarketplacePayment>();while(await r.ReadAsync())rows.Add(new(r.GetInt32(0),r.GetInt32(1),r.GetString(2),r.GetString(3),r.GetString(4),r.GetDecimal(5),r.GetDecimal(6),r.GetDecimal(7),r.GetString(8),r.GetString(9),r.GetString(10)));return rows;
    }
    public async Task<bool> InitiateAsync(int userId,int assignmentId,string method)
    {
        if(method is not ("Credit Card" or "Bank Transfer" or "PayPal"))return false;
        using var c=await OpenAsync();using var tx=c.BeginTransaction();using var cmd=c.CreateCommand();cmd.Transaction=tx;
        cmd.CommandText="INSERT INTO Payment(AssignmentID,Amount,PlatformFee,PaymentMethod,PaymentStatus) SELECT a.AssignmentID,"+Balance+",fn_CalculatePlatformFee("+Balance+",@Rate),@Method,'Pending'"+Joins+" WHERE "+ClientOwner+" AND c.AccountStatus='Active' AND a.AssignmentID=@ID AND a.AssignmentStatus='Completed' AND p.ProjectStatus='Completed' AND NOT "+Pending+" AND "+Balance+">0;";
        cmd.Parameters.AddWithValue("@UserID",userId);cmd.Parameters.AddWithValue("@ID",assignmentId);cmd.Parameters.AddWithValue("@Method",method);cmd.Parameters.AddWithValue("@Rate",(double)_rate);
        if(await cmd.ExecuteNonQueryAsync()!=1)return false;tx.Commit();return true;
    }
    public async Task<bool> VerifyAsync(int userId,int paymentId,bool approve)
    {
        using var c=await OpenAsync();using var cmd=c.CreateCommand();
        cmd.CommandText=@"UPDATE Payment SET PaymentStatus=@Status,VerifiedByAdminID=(SELECT AdminID FROM Admin WHERE UserID=@UserID) WHERE PaymentID=@ID AND PaymentStatus='Pending' AND "+AdminOwner;
        cmd.Parameters.AddWithValue("@UserID",userId);cmd.Parameters.AddWithValue("@ID",paymentId);cmd.Parameters.AddWithValue("@Status",approve?"Paid":"Failed");return await cmd.ExecuteNonQueryAsync()==1;
    }
}
public record PaymentDue(int AssignmentID,int ProjectID,string Title,string Freelancer,decimal Amount,decimal Fee,bool CanPay);
public record MarketplacePayment(int PaymentID,int AssignmentID,string Title,string Client,string Freelancer,decimal Amount,decimal Fee,decimal Net,string Date,string Method,string Status);
