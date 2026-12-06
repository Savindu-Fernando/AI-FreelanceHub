using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;

namespace AI_FreelanceHub.Web.Repositories
{
    public partial class AccountRepository
    {
        private readonly string _connectionString;

        public AccountRepository(IConfiguration configuration)
        {
            _connectionString = configuration
                .GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Database connection string not found.");
        }

        // Retrieve client profile information.
        public async Task<ClientProfile?> GetClientProfileAsync(
            int userId)
        {
            using var connection =
                new SqliteConnection(_connectionString);

            await connection.OpenAsync();

            using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT
                    c.ClientID,
                    COALESCE(c.OrganizationName, ''),
                    COALESCE(c.ContactPerson, ''),
                    COALESCE(c.Phone, ''),
                    COALESCE(c.Country, ''),
                    COALESCE(c.Industry, ''),
                    c.AccountStatus,
                    c.JoinDate,
                    u.Email

                FROM Client c

                JOIN UserAccount u
                    ON c.UserID = u.UserID

                WHERE c.UserID = @UserID
                  AND u.UserRole = 'Client'
                  AND u.IsActive = 1;
            ";

            command.Parameters.AddWithValue(
                "@UserID", userId);

            using var reader =
                await command.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
                return null;

            return new ClientProfile
            {
                ClientID = reader.GetInt32(0),
                OrganizationName = reader.GetString(1),
                ContactPerson = reader.GetString(2),
                Phone = reader.GetString(3),
                Country = reader.GetString(4),
                Industry = reader.GetString(5),
                AccountStatus = reader.GetString(6),
                JoinDate = reader.GetString(7),
                Email = reader.GetString(8)
            };
        }

        // Update client profile information.
        public async Task<bool> UpdateClientProfileAsync(
            int userId,
            string organizationName,
            string contactPerson,
            string phone,
            string country,
            string industry)
        {
            using var connection =
                new SqliteConnection(_connectionString);

            await connection.OpenAsync();

            using var command = connection.CreateCommand();

            command.CommandText = @"
                UPDATE Client

                SET OrganizationName = @OrganizationName,
                    ContactPerson = @ContactPerson,
                    Phone = @Phone,
                    Country = @Country,
                    Industry = @Industry

                WHERE UserID = @UserID

                  AND AccountStatus IN ('Active', 'Pending')

                  AND EXISTS (
                      SELECT 1
                      FROM UserAccount u
                      WHERE u.UserID = Client.UserID
                        AND u.IsActive = 1
                        AND u.UserRole = 'Client'
                  );
            ";

            command.Parameters.AddWithValue(
                "@UserID", userId);

            command.Parameters.AddWithValue(
                "@OrganizationName", organizationName.Trim());

            command.Parameters.AddWithValue(
                "@ContactPerson", contactPerson.Trim());

            command.Parameters.AddWithValue(
                "@Phone", phone.Trim());

            command.Parameters.AddWithValue(
                "@Country", country.Trim());

            command.Parameters.AddWithValue(
                "@Industry", industry.Trim());

            int affectedRows =
                await command.ExecuteNonQueryAsync();

            return affectedRows > 0;
        }


        public async Task<AccountInfo?> GetAccountAsync(int userId)
        {
            using var connection =
                new SqliteConnection(_connectionString);

            await connection.OpenAsync();

            using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT UserID, Email, PasswordHash, UserRole
                FROM UserAccount
                WHERE UserID = @UserID
                  AND IsActive = 1;
            ";

            command.Parameters.AddWithValue("@UserID", userId);

            using var reader = await command.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
                return null;

            return new AccountInfo
            {
                UserID = reader.GetInt32(0),
                Email = reader.GetString(1),
                PasswordHash = reader.GetString(2),
                UserRole = reader.GetString(3)
            };
        }


        public async Task<string?> UpdateEmailAsync(
            int userId,
            string newEmail,
            string currentPassword)
        {
            var account = await GetAccountAsync(userId);

            if (account == null)
                return "Account not found.";

            var hasher = new PasswordHasher<AccountInfo>();

            var verification = hasher.VerifyHashedPassword(
                account,
                account.PasswordHash,
                currentPassword);

            if (verification == PasswordVerificationResult.Failed)
                return "Your current password is incorrect.";

            newEmail = newEmail.Trim().ToLowerInvariant();

            if (string.Equals(
                account.Email,
                newEmail,
                StringComparison.OrdinalIgnoreCase))
            {
                return "This is already your current email address.";
            }

            using var connection =
                new SqliteConnection(_connectionString);

            await connection.OpenAsync();

            using var transaction = connection.BeginTransaction();

            // Check whether another account uses this email.
            using (var command = connection.CreateCommand())
            {
                command.Transaction = transaction;

                command.CommandText = @"
            SELECT COUNT(*)
            FROM UserAccount
            WHERE LOWER(Email) = LOWER(@Email)
              AND UserID != @UserID;
        ";

                command.Parameters.AddWithValue("@Email", newEmail);
                command.Parameters.AddWithValue("@UserID", userId);

                long existingAccounts = Convert.ToInt64(
                    await command.ExecuteScalarAsync());

                if (existingAccounts > 0)
                    return "This email address is already registered.";
            }

            // Update the email address.
            using (var command = connection.CreateCommand())
            {
                command.Transaction = transaction;

                command.CommandText = @"
            UPDATE UserAccount
            SET Email = @Email
            WHERE UserID = @UserID
              AND IsActive = 1
              AND PasswordHash = @OriginalHash;
        ";

                command.Parameters.AddWithValue("@Email", newEmail);
                command.Parameters.AddWithValue("@UserID", userId);

                command.Parameters.AddWithValue(
                    "@OriginalHash", account.PasswordHash);

                int affectedRows =
                    await command.ExecuteNonQueryAsync();

                if (affectedRows == 0)
                    return "Your account has changed. Please try again.";
            }

            transaction.Commit();

            return null;
        }


        public async Task<string?> UpdatePasswordAsync(
            int userId,
            string currentPassword,
            string newPassword)
        {
            if (string.IsNullOrWhiteSpace(newPassword) ||
                newPassword.Length < 8 ||
                newPassword.Length > 128)
            {
                return "Password must contain between 8 and 128 characters.";
            }

            var account = await GetAccountAsync(userId);

            if (account == null)
                return "Account not found.";

            var hasher = new PasswordHasher<AccountInfo>();

            var verification = hasher.VerifyHashedPassword(
                account,
                account.PasswordHash,
                currentPassword);

            if (verification == PasswordVerificationResult.Failed)
                return "Your current password is incorrect.";

            if (currentPassword == newPassword)
                return "Your new password must be different.";

            // Hash the new password before storing it.
            string newPasswordHash =
                hasher.HashPassword(account, newPassword);

            using var connection =
                new SqliteConnection(_connectionString);

            await connection.OpenAsync();

            using var command = connection.CreateCommand();

            command.CommandText = @"
        UPDATE UserAccount
        SET PasswordHash = @PasswordHash
        WHERE UserID = @UserID
          AND IsActive = 1
          AND PasswordHash = @OriginalHash;
    ";

            command.Parameters.AddWithValue(
                "@PasswordHash", newPasswordHash);

            command.Parameters.AddWithValue(
                "@OriginalHash", account.PasswordHash);

            command.Parameters.AddWithValue(
                "@UserID", userId);

            int affectedRows =
                await command.ExecuteNonQueryAsync();

            return affectedRows > 0
                ? null
                : "Unable to update your password. Please try again.";
        }

        public async Task<string?> GetDisplayNameAsync(int userId)
        {
            using var connection =
                new SqliteConnection(_connectionString);

            await connection.OpenAsync();

            using var command = connection.CreateCommand();

            command.CommandText = @"
        SELECT
            CASE
                WHEN u.UserRole = 'Client'
                    THEN c.ContactPerson

                WHEN u.UserRole = 'Freelancer'
                    THEN TRIM(
                        COALESCE(f.FirstName, '') || ' ' ||
                        COALESCE(f.LastName, '')
                    )

                ELSE u.UserRole
            END

        FROM UserAccount u

        LEFT JOIN Client c
            ON u.UserID = c.UserID

        LEFT JOIN Freelancer f
            ON u.UserID = f.UserID

        WHERE u.UserID = @UserID
          AND u.IsActive = 1;
    ";

            command.Parameters.AddWithValue("@UserID", userId);

            var result = await command.ExecuteScalarAsync();

            return result == null || result == DBNull.Value
                ? null
                : result.ToString();
        }

    }

    // Client profile data model.
    public class ClientProfile
    {
        public int ClientID { get; set; }

        public string OrganizationName { get; set; }
            = string.Empty;

        public string ContactPerson { get; set; }
            = string.Empty;

        public string Phone { get; set; }
            = string.Empty;

        public string Country { get; set; }
            = string.Empty;

        public string Industry { get; set; }
            = string.Empty;

        public string AccountStatus { get; set; }
            = string.Empty;

        public string JoinDate { get; set; }
            = string.Empty;

        public string Email { get; set; }
            = string.Empty;
    }


    public class AccountInfo
    {
        public int UserID { get; set; }

        public string Email { get; set; }
            = string.Empty;

        public string PasswordHash { get; set; }
            = string.Empty;

        public string UserRole { get; set; }
            = string.Empty;
    }

}
