using ABS.Application.Interfaces;
using ABS.Domain.Entities;
using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Repositories;
using ABS.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ABS.CreationPersistence.Tests;

public sealed class PreviewCreationAuthorizationDenialTests
{
    [Fact]
    [Trait("Category", "CreationDatabase")]
    public async Task MissingAuthorization_DeniesCreationWithoutWrites()
    {
        string connectionString =
            CreationDatabaseGuard.GetApprovedConnectionString();

        await using (var connection = new NpgsqlConnection(connectionString))
        {
            await connection.OpenAsync();
            await CreationDatabaseGuard.VerifyDatabaseIdentityAsync(connection);
        }

        var options = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        DateTimeOffset timestamp = DateTimeOffset.UtcNow;
        Guid correlationId = Guid.NewGuid();

        var audit = new CreationAuditContext(
            1,
            "ABS-171 authorization denial test",
            correlationId,
            timestamp);

        await using var db = new BankingDbContext(options);

        bool authorizationExists =
            await db.SyntheticDataAuthorizations.AsNoTracking()
                .AnyAsync(x => x.DatasetCode ==
                    PreviewDatabaseAuthorizationPreflight.AuthorizationCode);

        Assert.False(
            authorizationExists,
            "Test requires an absent preview authorization record.");

        var persistence = new PreviewCustomerCreationPersistence(db, new PreviewDatabaseIdentity("abs_creation_test", "abs_creation_test", "127.0.0.1", 5433));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => persistence.CreateIndividualWithGeneratedNumberAsync(
                    "Preview",
                    null,
                    "Denied",
                    new DateOnly(1990, 1, 15),
                    DateOnly.FromDateTime(timestamp.UtcDateTime),
                    audit));

        await using var verifyDb = new BankingDbContext(options);

        Assert.False(await verifyDb.CreationAudits.AsNoTracking()
            .AnyAsync(x => x.CorrelationId == correlationId));
    }
}
