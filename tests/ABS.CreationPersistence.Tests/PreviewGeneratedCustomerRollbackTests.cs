using ABS.Application.Interfaces;
using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Repositories;
using ABS.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;

namespace ABS.CreationPersistence.Tests;

public sealed class PreviewGeneratedCustomerRollbackTests
{
    private sealed class AuditFailureInterceptor : SaveChangesInterceptor
    {
        public int SaveAttempts { get; private set; }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            SaveAttempts++;

            if (SaveAttempts == 2)
            {
                throw new InvalidOperationException(
                    "ABS-171 simulated audit persistence failure.");
            }

            return base.SavingChangesAsync(
                eventData, result, cancellationToken);
        }
    }

    [Fact]
    [Trait("Category", "CreationDatabase")]
    public async Task GeneratedCreation_AuditFailure_RollsBackCustomer()
    {
        string connectionString =
            CreationDatabaseGuard.GetApprovedConnectionString();

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await CreationDatabaseGuard.VerifyDatabaseIdentityAsync(connection);

        const string code =
            PreviewDatabaseAuthorizationPreflight.AuthorizationCode;
        const string owner = "ABS-171 rollback test";

        await using (var check = new NpgsqlCommand(
            """
            SELECT COUNT(*)
            FROM configuration.synthetic_data_authorizations
            WHERE dataset_code = @code;
            """, connection))
        {
            check.Parameters.AddWithValue("code", code);
            Assert.Equal(0L, (long)(await check.ExecuteScalarAsync())!);
        }

        var identity = new PreviewDatabaseIdentity(
            "abs_creation_test", "abs_creation_test", "127.0.0.1", 5433);

        var interceptor = new AuditFailureInterceptor();

        var writeOptions = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql(connectionString)
            .AddInterceptors(interceptor)
            .Options;

        var verifyOptions = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        DateTimeOffset timestamp = DateTimeOffset.UtcNow;
        Guid correlationId = Guid.NewGuid();

        var audit = new CreationAuditContext(
            1,
            "ABS-171 simulated rollback test",
            correlationId,
            timestamp);

        bool authorizationInserted = false;

        try
        {
            await using (var insert = new NpgsqlCommand(
                """
                INSERT INTO configuration.synthetic_data_authorizations
                    (dataset_code, is_authorized, authorized_at, authorized_by)
                VALUES (@code, TRUE, NOW(), @owner);
                """, connection))
            {
                insert.Parameters.AddWithValue("code", code);
                insert.Parameters.AddWithValue("owner", owner);
                Assert.Equal(1, await insert.ExecuteNonQueryAsync());
                authorizationInserted = true;
            }

            await using (var writeDb = new BankingDbContext(writeOptions))
            {
                var persistence = new PreviewCustomerCreationPersistence(
                    writeDb, identity);

                var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                    () => persistence.CreateIndividualWithGeneratedNumberAsync(
                        "Rollback",
                        null,
                        "Verification",
                        new DateOnly(1990, 1, 15),
                        DateOnly.FromDateTime(timestamp.UtcDateTime),
                        audit));

                Assert.Equal(
                    "ABS-171 simulated audit persistence failure.",
                    exception.Message);
            }

            Assert.Equal(2, interceptor.SaveAttempts);

            await using var verifyDb = new BankingDbContext(verifyOptions);

            Assert.False(await verifyDb.CreationAudits.AsNoTracking()
                .AnyAsync(x => x.CorrelationId == correlationId));

            Assert.False(await verifyDb.IndividualCustomers.AsNoTracking()
                .AnyAsync(x =>
                    x.FirstName == "Rollback" &&
                    x.LastName == "Verification"));

            Assert.False(await verifyDb.Customers.AsNoTracking()
                .AnyAsync(x => x.CreatedAt == timestamp &&
                    x.CustomerNumber.StartsWith("PREVIEW")));
        }
        finally
        {
            await CreationDatabaseGuard.VerifyDatabaseIdentityAsync(connection);

            if (authorizationInserted)
            {
                await using var delete = new NpgsqlCommand(
                    """
                    DELETE FROM configuration.synthetic_data_authorizations
                    WHERE dataset_code = @code
                      AND is_authorized = TRUE
                      AND authorized_by = @owner;
                    """, connection);

                delete.Parameters.AddWithValue("code", code);
                delete.Parameters.AddWithValue("owner", owner);
                Assert.Equal(1, await delete.ExecuteNonQueryAsync());
            }
        }
    }
}
