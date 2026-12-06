using Microsoft.Data.Sqlite;

namespace AI_FreelanceHub.Web.Repositories;

public partial class AccountRepository
{
    public async Task<FreelancerProfile?> GetFreelancerProfileAsync(int userId)
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = @"SELECT f.FreelancerID, f.FirstName, f.LastName,
            COALESCE(f.Phone,''), f.Country, f.HourlyRate, COALESCE(f.Bio,''),
            f.AccountStatus, f.JoinDate, u.Email
            FROM Freelancer f JOIN UserAccount u ON u.UserID=f.UserID
            WHERE f.UserID=@UserID AND u.UserRole='Freelancer' AND u.IsActive=1;";
        command.Parameters.AddWithValue("@UserID", userId);
        FreelancerProfile profile;
        using (var reader = await command.ExecuteReaderAsync())
        {
            if (!await reader.ReadAsync()) return null;
            profile = new FreelancerProfile
            {
                FreelancerID=reader.GetInt32(0), FirstName=reader.GetString(1),
                LastName=reader.GetString(2), Phone=reader.GetString(3),
                Country=reader.GetString(4), HourlyRate=reader.GetDecimal(5),
                Bio=reader.GetString(6), AccountStatus=reader.GetString(7),
                JoinDate=reader.GetString(8), Email=reader.GetString(9)
            };
        }
        command.Parameters.Clear();
        command.CommandText = @"SELECT SkillID, ProficiencyLevel, YearsExperience
            FROM FreelancerSkill WHERE FreelancerID=@ID ORDER BY SkillID;";
        command.Parameters.AddWithValue("@ID", profile.FreelancerID);
        using (var reader = await command.ExecuteReaderAsync())
            while (await reader.ReadAsync())
                profile.Skills.Add(new FreelancerSkillInput {
                    SkillID=reader.GetInt32(0), ProficiencyLevel=reader.GetString(1),
                    YearsExperience=reader.GetInt32(2) });
        return profile;
    }

    public async Task<List<FreelancerSkillOption>> GetFreelancerSkillOptionsAsync()
    {
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT SkillID, SkillName FROM AISkill ORDER BY SkillName;";
        using var reader = await command.ExecuteReaderAsync();
        var result = new List<FreelancerSkillOption>();
        while (await reader.ReadAsync())
            result.Add(new FreelancerSkillOption(reader.GetInt32(0), reader.GetString(1)));
        return result;
    }

    public async Task<bool> UpdateFreelancerProfileAsync(int userId,
        string firstName, string lastName, string? phone, string country,
        decimal hourlyRate, string? bio, List<FreelancerSkillInput> skills)
    {
        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName)
            || string.IsNullOrWhiteSpace(country) || hourlyRate < 0
            || skills.Any(s => s.SkillID <= 0 || s.YearsExperience < 0 ||
                !FreelancerSkillInput.Levels.Contains(s.ProficiencyLevel))
            || skills.Select(s => s.SkillID).Distinct().Count() != skills.Count)
            return false;
        using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = @"UPDATE Freelancer SET FirstName=@First, LastName=@Last,
            Phone=@Phone, Country=@Country, HourlyRate=@Rate, Bio=@Bio
            WHERE UserID=@UserID AND AccountStatus IN ('Active','Pending')
              AND EXISTS (SELECT 1 FROM UserAccount u WHERE u.UserID=Freelancer.UserID
                AND u.IsActive=1 AND u.UserRole='Freelancer') RETURNING FreelancerID;";
        command.Parameters.AddWithValue("@First", firstName.Trim());
        command.Parameters.AddWithValue("@Last", lastName.Trim());
        command.Parameters.AddWithValue("@Phone", (object?)phone?.Trim() ?? DBNull.Value);
        command.Parameters.AddWithValue("@Country", country.Trim());
        command.Parameters.AddWithValue("@Rate", hourlyRate);
        command.Parameters.AddWithValue("@Bio", (object?)bio?.Trim() ?? DBNull.Value);
        command.Parameters.AddWithValue("@UserID", userId);
        var id = await command.ExecuteScalarAsync();
        if (id == null || id == DBNull.Value) return false;
        command.Parameters.Clear();
        command.CommandText = "DELETE FROM FreelancerSkill WHERE FreelancerID=@ID;";
        command.Parameters.AddWithValue("@ID", Convert.ToInt32(id));
        await command.ExecuteNonQueryAsync();
        foreach (var skill in skills)
        {
            command.Parameters.Clear();
            command.CommandText = @"INSERT INTO FreelancerSkill
                (FreelancerID, SkillID, ProficiencyLevel, YearsExperience)
                VALUES (@ID,@Skill,@Level,@Years);";
            command.Parameters.AddWithValue("@ID", Convert.ToInt32(id));
            command.Parameters.AddWithValue("@Skill", skill.SkillID);
            command.Parameters.AddWithValue("@Level", skill.ProficiencyLevel);
            command.Parameters.AddWithValue("@Years", skill.YearsExperience);
            await command.ExecuteNonQueryAsync();
        }
        transaction.Commit();
        return true;
    }
}

public class FreelancerProfile
{
    public int FreelancerID { get; set; }
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Country { get; set; } = "";
    public decimal HourlyRate { get; set; }
    public string Bio { get; set; } = "";
    public string AccountStatus { get; set; } = "";
    public string JoinDate { get; set; } = "";
    public string Email { get; set; } = "";
    public List<FreelancerSkillInput> Skills { get; set; } = new();
    public bool IsComplete => HourlyRate > 0 && !string.IsNullOrWhiteSpace(Bio) && Skills.Count > 0;
}

public record FreelancerSkillOption(int SkillID, string SkillName);

public class FreelancerSkillInput
{
    public static readonly string[] Levels = { "Beginner", "Intermediate", "Advanced", "Expert" };
    public int SkillID { get; set; }
    public string ProficiencyLevel { get; set; } = "Intermediate";
    public int YearsExperience { get; set; }
}
