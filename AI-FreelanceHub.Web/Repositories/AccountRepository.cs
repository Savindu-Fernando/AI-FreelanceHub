using Microsoft.Data.Sqlite;

namespace AI_FreelanceHub.Web.Repositories
{
    public class AccountRepository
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
}
