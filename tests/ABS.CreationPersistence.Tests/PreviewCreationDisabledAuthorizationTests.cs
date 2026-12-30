using ABS.Application.Interfaces;
using ABS.Domain.Entities;
using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Repositories;
using ABS.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ABS.CreationPersistence.Tests;

public sealed class PreviewCreationDisabledAuthorizationTests
{
    [Fact]
    [Trait("Category", "CreationDatabase")]
    public async Task DisabledAuthorization_DeniesCreationWithoutWrites()
    {
        string connectionString =
            CreationDatabaseGuard.GetApprovedConnectionString();

        await using var setupConnection =
            new NpgsqlConnection(connectionString);

        await setupConnection.OpenAsync();
        await CreationDatabaseGuard.VerifyDatabaseIdentityAsync(
            setupConnection);

        await using (var check = new NpgsqlCommand(
            """
            SELECT COUNT(*)
            FROM configuration.synthetic_data_authorizations
            WHERE dataset_code = @code;
            """, setupConnection))
        {
            check.Parameters.AddWithValue(
                "code",
                PreviewDatabaseAuthorizationPreflight.AuthorizationCode);

            Assert.Equal(0L, (long)(await check.ExecuteScalarAsync())!);
        }

        await using (var insert = new NpgsqlCommand(
            """
            INSERT INTO configuration.synthetic_data_authorizations
                (dataset_code, is_authorized, authorized_at, authorized_by)
            VALUES (@code, FALSE, NOW(), 'ABS-171 isolated test');
            """, setupConnection))
        {
            insert.Parameters.AddWithValue(
                "code",
                PreviewDatabaseAuthorizationPreflight.AuthorizationCode);

            await insert.ExecuteNonQueryAsync();
        }

        try
        {
            var options = new DbContextOptionsBuilder<BankingDbContext>()
                .UseNpgsql(connectionString)
                .Options;

            DateTimeOffset timestamp = DateTimeOffset.UtcNow;
            Guid correlationId = Guid.NewGuid();

            var audit = new CreationAuditContext(
                1,
                "ABS-171 disabled authorization test",
                correlationId,
                timestamp);

            await using var db = new BankingDbContext(options);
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
        finally
        {
            await using var cleanup = new NpgsqlCommand(
                """
                DELETE FROM configuration.synthetic_data_authorizations
                WHERE dataset_code = @code
                  AND is_authorized = FALSE
                  AND authorized_by = 'ABS-171 isolated test';
                """, setupConnection);

            cleanup.Parameters.AddWithValue(
                "code",
                PreviewDatabaseAuthorizationPreflight.AuthorizationCode);

            Assert.Equal(1, await cleanup.ExecuteNonQueryAsync());
        }
    }
}
