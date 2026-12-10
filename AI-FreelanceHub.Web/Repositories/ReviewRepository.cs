using Microsoft.Data.Sqlite;

namespace AI_FreelanceHub.Web.Repositories;

public class ReviewRepository
{
    private readonly string _connectionString;

    public ReviewRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Missing database connection string.");
    }

    private const string ClientAssignment = @"
        FROM Assignment a
        JOIN Project p ON p.ProjectID = a.ProjectID
        JOIN Client c ON c.ClientID = p.ClientID
        JOIN UserAccount u ON u.UserID = c.UserID
        JOIN Freelancer f ON f.FreelancerID = a.FreelancerID
        LEFT JOIN Review r ON r.AssignmentID = a.AssignmentID
            AND r.ReviewerType = 'Client'
        WHERE c.UserID = @UserID
          AND u.UserRole = 'Client'
          AND u.IsActive = 1
          AND a.AssignmentID = @ID";

    // Use the same rounded outstanding balance rule as PaymentRepository.
    private const string Eligible = @"
        c.AccountStatus = 'Active'
        AND a.AssignmentStatus = 'Completed'
        AND p.ProjectStatus = 'Completed'
        AND ROUND(a.AgreedAmount - COALESCE((
            SELECT SUM(pay.Amount)
            FROM Payment pay
            WHERE pay.AssignmentID = a.AssignmentID
              AND pay.PaymentStatus = 'Paid'
        ), 0), 2) <= 0
        AND r.ReviewID IS NULL";

    public async Task<ReviewOpportunity?> GetOpportunityAsync(int userId, int assignmentId)
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        using var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT a.AssignmentID, p.ProjectID, p.Title,
                   f.FirstName || ' ' || f.LastName,
                   CASE WHEN " + Eligible + @" THEN 1 ELSE 0 END,
                   r.Rating, COALESCE(r.Comment, '')
            " + ClientAssignment + ";";

        command.Parameters.AddWithValue("@UserID", userId);
        command.Parameters.AddWithValue("@ID", assignmentId);

        using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return null;
        }

        return new ReviewOpportunity(
            reader.GetInt32(0),
            reader.GetInt32(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetInt32(4) == 1,
            reader.IsDBNull(5) ? null : reader.GetInt32(5),
            reader.GetString(6));
    }

    public async Task<bool> SubmitAsync(int userId, int assignmentId, int rating, string? comment)
    {
        if (rating < 1 || rating > 5 || string.IsNullOrWhiteSpace(comment)
            || comment.Trim().Length > 1000)
        {
            return false;
        }

        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        // One atomic statement verifies ownership, payment and completion.
        // The existing unique constraint prevents duplicate client reviews.
        using var command = connection.CreateCommand();
        command.CommandText = @"
            INSERT INTO Review (AssignmentID, ReviewerType, Rating, Comment)
            SELECT a.AssignmentID, 'Client', @Rating, @Comment
            " + ClientAssignment + " AND " + Eligible + ";";

        command.Parameters.AddWithValue("@UserID", userId);
        command.Parameters.AddWithValue("@ID", assignmentId);
        command.Parameters.AddWithValue("@Rating", rating);
        command.Parameters.AddWithValue("@Comment", comment.Trim());

        return await command.ExecuteNonQueryAsync() == 1;
    }

    public async Task<List<FreelancerReview>> GetMyReviewsAsync(int userId)
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();

        using var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT v.ReviewID, v.ProjectTitle, v.ClientName,
                   v.Rating, v.Comment, v.ReviewDate
            FROM vw_FreelancerClientReviews v
            JOIN Freelancer f ON f.FreelancerID = v.FreelancerID
            JOIN UserAccount u ON u.UserID = f.UserID
            WHERE f.UserID = @UserID
              AND u.UserRole = 'Freelancer'
              AND u.IsActive = 1
            ORDER BY v.ReviewDate DESC, v.ReviewID DESC;";

        command.Parameters.AddWithValue("@UserID", userId);

        var reviews = new List<FreelancerReview>();
        using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            reviews.Add(new FreelancerReview(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetInt32(3),
                reader.GetString(4),
                reader.GetString(5)));
        }

        return reviews;
    }
}

public record ReviewOpportunity(
    int AssignmentID,
    int ProjectID,
    string ProjectTitle,
    string FreelancerName,
    bool CanReview,
    int? ExistingRating,
    string ExistingComment);

public record FreelancerReview(
    int ReviewID,
    string ProjectTitle,
    string ClientName,
    int Rating,
    string Comment,
    string ReviewDate);
