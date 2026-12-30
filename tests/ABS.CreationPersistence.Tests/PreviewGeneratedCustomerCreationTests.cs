using ABS.Application.Interfaces;
using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Repositories;
using ABS.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ABS.CreationPersistence.Tests;

public sealed class PreviewGeneratedCustomerCreationTests
{
    [Fact]
    [Trait("Category", "CreationDatabase")]
    public async Task GeneratedCreation_PersistsCustomerAndAudit()
    {
        string connectionString =
            CreationDatabaseGuard.GetApprovedConnectionString();

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await CreationDatabaseGuard.VerifyDatabaseIdentityAsync(connection);

        const string code =
            PreviewDatabaseAuthorizationPreflight.AuthorizationCode;
        const string owner = "ABS-171 generated creation test";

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

        var options = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        var identity = new PreviewDatabaseIdentity(
            "abs_creation_test",
            "abs_creation_test",
            "127.0.0.1",
            5433);

        DateTimeOffset timestamp = DateTimeOffset.UtcNow;
        Guid correlationId = Guid.NewGuid();

        var audit = new CreationAuditContext(
            1,
            "ABS-171 generated customer integration test",
            correlationId,
            timestamp);

        string? customerNumber = null;
        long customerId = 0;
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

            await using (var writeDb = new BankingDbContext(options))
            {
                var persistence = new PreviewCustomerCreationPersistence(
                    writeDb, identity);

                (customerId, customerNumber) =
                    await persistence.CreateIndividualWithGeneratedNumberAsync(
                        "Generated",
                        null,
                        "Customer",
                        new DateOnly(1990, 1, 15),
                        DateOnly.FromDateTime(timestamp.UtcDateTime),
                        audit);
            }

            Assert.True(customerId > 0);
            Assert.Matches(@"^PREVIEW[0-9]{8}$", customerNumber);

            await using var verifyDb = new BankingDbContext(options);

            var savedCustomer = await verifyDb.Customers.AsNoTracking()
                .SingleAsync(x => x.CustomerId == customerId);

            var savedIndividual =
                await verifyDb.IndividualCustomers.AsNoTracking()
                    .SingleAsync(x => x.CustomerId == customerId);

            var savedAudit = await verifyDb.CreationAudits.AsNoTracking()
                .SingleAsync(x =>
                    x.EntityType == "CUSTOMER" &&
                    x.EntityId == customerId &&
                    x.CorrelationId == correlationId);

            Assert.Equal(customerNumber, savedCustomer.CustomerNumber);
            Assert.Equal("Generated", savedIndividual.FirstName);
            Assert.Equal("Customer", savedIndividual.LastName);
            Assert.Equal(audit.Reason, savedAudit.Reason);
            Assert.Equal(audit.ActorId, savedAudit.ActorId);
        }
        finally
        {
            await CreationDatabaseGuard.VerifyDatabaseIdentityAsync(connection);

            if (customerId > 0 && customerNumber is not null)
            {
                await using var cleanupDb = new BankingDbContext(options);

                var ownedCustomer = await cleanupDb.Customers
                    .SingleOrDefaultAsync(x =>
                        x.CustomerId == customerId &&
                        x.CustomerNumber == customerNumber);

                if (ownedCustomer is not null)
                {
                    var ownedAudits = await cleanupDb.CreationAudits
                        .Where(x =>
                            x.EntityType == "CUSTOMER" &&
                            x.EntityId == customerId &&
                            x.CorrelationId == correlationId)
                        .ToListAsync();

                    Assert.Single(ownedAudits);

                    var ownedIndividual =
                        await cleanupDb.IndividualCustomers
                            .SingleAsync(x => x.CustomerId == customerId);

                    await using var transaction =
                        await cleanupDb.Database.BeginTransactionAsync();

                    cleanupDb.CreationAudits.RemoveRange(ownedAudits);
                    cleanupDb.IndividualCustomers.Remove(ownedIndividual);
                    cleanupDb.Customers.Remove(ownedCustomer);

                    await cleanupDb.SaveChangesAsync();
                    await transaction.CommitAsync();
                }
            }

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
