using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ABS.CreationPersistence.Tests;

public sealed class PreviewDatabaseReadinessTests
{
    [Fact]
    [Trait("Category", "CreationDatabase")]
    public async Task PreviewDatabase_ReadinessIsReportedWithoutWrites()
    {
        string connectionString =
            CreationDatabaseGuard.GetApprovedConnectionString();

        await using (var connection =
            new NpgsqlConnection(connectionString))
        {
            await connection.OpenAsync();

            await CreationDatabaseGuard.VerifyDatabaseIdentityAsync(
                connection);
        }

        var options = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        await using var dbContext = new BankingDbContext(options);

        var preflight = new PreviewDatabaseAuthorizationPreflight();

        bool authorized = await preflight.VerifyAsync(dbContext);

        string[] appliedMigrations =
            (await dbContext.Database.GetAppliedMigrationsAsync())
            .ToArray();

        string[] pendingMigrations =
            (await dbContext.Database.GetPendingMigrationsAsync())
            .ToArray();

        var authorization = await dbContext.SyntheticDataAuthorizations
            .AsNoTracking()
            .Where(x => x.DatasetCode ==
                PreviewDatabaseAuthorizationPreflight.AuthorizationCode)
            .Select(x => new
            {
                x.IsAuthorized,
                x.AuthorizedBy
            })
            .SingleOrDefaultAsync();

        Console.WriteLine(
            $"Applied migrations: {appliedMigrations.Length}");

        Console.WriteLine(
            $"Pending migrations: {pendingMigrations.Length}");

        Console.WriteLine(
            $"Preview authorization record exists: {authorization is not null}");

        Console.WriteLine(
            $"Preview authorization enabled: {authorization?.IsAuthorized ?? false}");

        Console.WriteLine(
            $"Preview authorization preflight passed: {authorized}");

        Assert.Contains(
            "20261224060040_AddSyntheticDataAuthorization",
            appliedMigrations);

        Assert.Empty(pendingMigrations);

        Assert.Equal(
            authorization is
            {
                IsAuthorized: true,
                AuthorizedBy: not null
            } &&
            !string.IsNullOrWhiteSpace(authorization.AuthorizedBy),
            authorized);
    }
}
