using Microsoft.Data.Sqlite;

namespace AI_FreelanceHub.Web.Data;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(
        string connectionString,
        string schemaFilePath,
        string sampleDataFilePath)
    {
        if (!File.Exists(schemaFilePath))
        {
            throw new FileNotFoundException(
                "The SQLite table creation script was not found.",
                schemaFilePath);
        }

        if (!File.Exists(sampleDataFilePath))
        {
            throw new FileNotFoundException(
                "The SQLite sample data script was not found.",
                sampleDataFilePath);
        }

        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync();

        // Enforce foreign-key relationships on this connection.
        await using (var foreignKeysCommand = connection.CreateCommand())
        {
            foreignKeysCommand.CommandText = "PRAGMA foreign_keys = ON;";
            await foreignKeysCommand.ExecuteNonQueryAsync();
        }

        // If the main table exists, the database has already been initialized.
        await using (var checkCommand = connection.CreateCommand())
        {
            checkCommand.CommandText = """
                SELECT COUNT(*)
                FROM sqlite_master
                WHERE type = 'table' AND name = 'UserAccount';
                """;

            var tableExists = Convert.ToInt64(await checkCommand.ExecuteScalarAsync()) > 0;

            if (tableExists)
            {
                return;
            }
        }

        var schemaSql = await File.ReadAllTextAsync(schemaFilePath);
        var sampleDataSql = await File.ReadAllTextAsync(sampleDataFilePath);

        // Run schema and sample data together. If either fails, roll back both.
        using var transaction = connection.BeginTransaction();

        try
        {
            await ExecuteScriptAsync(connection, transaction, schemaSql);
            await ExecuteScriptAsync(connection, transaction, sampleDataSql);

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    private static async Task ExecuteScriptAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string sql)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;

        await command.ExecuteNonQueryAsync();
    }
}
