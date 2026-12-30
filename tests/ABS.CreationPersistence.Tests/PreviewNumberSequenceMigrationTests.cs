using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ABS.CreationPersistence.Tests;

public sealed class PreviewNumberSequenceMigrationTests
{
    private const string TargetMigration =
        "20261230091119_AddPreviewCustomerNumberSequence";

    private static readonly string[] ExpectedApplied =
    [
        "20261223064925_InitialBankingSchema",
        "20261224060040_AddSyntheticDataAuthorization",
        "20261224063431_SeedUsdCurrencyReference"
    ];

    [Fact]
    [Trait("Category", "CreationDatabase")]
    public async Task ApplyPreviewNumberSequence_OnlyToApprovedDatabase()
    {
        if (Environment.GetEnvironmentVariable(
                "ABS_APPLY_PREVIEW_NUMBER_MIGRATION") != "YES")
        {
            throw new InvalidOperationException(
                "Explicit preview sequence migration opt-in is required.");
        }

        string connectionString =
            CreationDatabaseGuard.GetApprovedConnectionString();

        await using var connection =
            new NpgsqlConnection(connectionString);

        await connection.OpenAsync();

        await CreationDatabaseGuard.VerifyDatabaseIdentityAsync(connection);

        var options = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        await using var dbContext = new BankingDbContext(options);

        string[] applied =
            (await dbContext.Database.GetAppliedMigrationsAsync())
            .ToArray();

        string[] pending =
            (await dbContext.Database.GetPendingMigrationsAsync())
            .ToArray();

        Assert.Equal(
            ExpectedApplied.OrderBy(x => x),
            applied.OrderBy(x => x));

        Assert.Equal([TargetMigration], pending);

        var authorization = await dbContext.SyntheticDataAuthorizations
            .AsNoTracking()
            .SingleOrDefaultAsync(x =>
                x.DatasetCode ==
                PreviewDatabaseAuthorizationPreflight.AuthorizationCode);

        Assert.False(authorization?.IsAuthorized ?? false);

        await dbContext.Database.MigrateAsync(TargetMigration);

        Assert.Empty(
            await dbContext.Database.GetPendingMigrationsAsync());
    }
}
