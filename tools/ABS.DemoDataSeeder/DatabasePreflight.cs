using Npgsql;
using Microsoft.EntityFrameworkCore;
using ABS.Infrastructure.Persistence;

namespace ABS.DemoDataSeeder;

internal static class DatabasePreflight
{
    public static async Task<bool> VerifyAsync(
        string connectionString,
        string expectedDatabase,
        string expectedRole,
        int expectedPort)
    {
        await using var connection =
            new NpgsqlConnection(connectionString);

        await connection.OpenAsync();

        const string sql = """
            SELECT current_database(),
                   current_user,
                   inet_server_port();
            """;

        await using var command =
            new NpgsqlCommand(sql, connection);

        await using var reader =
            await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
        {
            Console.Error.WriteLine(
                "[REJECTED] Database identity query returned no rows.");
            return false;
        }

        string actualDatabase = reader.GetString(0);
        string actualRole = reader.GetString(1);
        int actualPort = reader.IsDBNull(2)
            ? 0
            : reader.GetInt32(2);

        if (actualDatabase != expectedDatabase ||
            actualRole != expectedRole ||
            actualPort != expectedPort)
        {
            Console.Error.WriteLine(
                "[REJECTED] Database identity mismatch.");
            return false;
        }

        Console.WriteLine(
            "[PASS] Connected database identity verified.");

        await reader.DisposeAsync();

        var options = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        await using var dbContext = new BankingDbContext(options);

        const string requiredMigration =
            "20261223064925_InitialBankingSchema";

        string[] appliedMigrations =
            (await dbContext.Database.GetAppliedMigrationsAsync())
                .ToArray();

        if (!appliedMigrations.Contains(requiredMigration))
        {
            Console.Error.WriteLine(
                "[REJECTED] Required banking schema migration is missing.");
            return false;
        }

        string[] pendingMigrations =
            (await dbContext.Database.GetPendingMigrationsAsync())
                .ToArray();

        if (pendingMigrations.Length != 0)
        {
            Console.Error.WriteLine(
                "[REJECTED] Database has pending EF Core migrations.");
            return false;
        }

        Console.WriteLine(
            "[PASS] Required banking schema migration applied.");
        Console.WriteLine(
            "[PASS] No pending EF Core migrations.");

        const string datasetCode = "ABS_DEMO_V1";

        bool isAuthorized = await dbContext.SyntheticDataAuthorizations
            .AsNoTracking()
            .AnyAsync(x =>
                x.DatasetCode == datasetCode &&
                x.IsAuthorized &&
                x.AuthorizedBy != "");

        if (!isAuthorized)
        {
            Console.Error.WriteLine(
                "[REJECTED] Synthetic dataset is not authorized.");
            return false;
        }

        Console.WriteLine(
            "[PASS] Synthetic dataset authorization verified.");

        return true;
    }
}
