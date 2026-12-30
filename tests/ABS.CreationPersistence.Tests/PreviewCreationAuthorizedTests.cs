using ABS.Application.Interfaces;
using ABS.Domain.Entities;
using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Repositories;
using ABS.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ABS.CreationPersistence.Tests;

public sealed class PreviewCreationAuthorizedTests
{
    [Fact]
    [Trait("Category", "CreationDatabase")]
    public async Task AuthorizedPreviewCreation_PersistsCustomerAndAudit()
    {
        string connectionString =
            CreationDatabaseGuard.GetApprovedConnectionString();

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await CreationDatabaseGuard.VerifyDatabaseIdentityAsync(connection);

        var options = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        const string authorizationCode =
            PreviewDatabaseAuthorizationPreflight.AuthorizationCode;

        const string testOwner = "ABS-171 authorized integration test";

        await using (var check = new NpgsqlCommand(
            """
            SELECT COUNT(*)
            FROM configuration.synthetic_data_authorizations
            WHERE dataset_code = @code;
            """, connection))
        {
            check.Parameters.AddWithValue("code", authorizationCode);
            Assert.Equal(0L, (long)(await check.ExecuteScalarAsync())!);
        }

        DateTimeOffset timestamp = DateTimeOffset.UtcNow;
        Guid correlationId = Guid.NewGuid();
        long customerId = 0;
        string customerNumber = string.Empty;

        try
        {
            await using (var insert = new NpgsqlCommand(
                """
                INSERT INTO configuration.synthetic_data_authorizations
                    (dataset_code, is_authorized, authorized_at, authorized_by)
                VALUES (@code, TRUE, NOW(), @owner);
                """, connection))
            {
                insert.Parameters.AddWithValue("code", authorizationCode);
                insert.Parameters.AddWithValue("owner", testOwner);
                Assert.Equal(1, await insert.ExecuteNonQueryAsync());
            }

            var audit = new CreationAuditContext(
                1,
                "ABS-171 authorized creation integration test",
                correlationId,
                timestamp);

            await using (var writeDb = new BankingDbContext(options))
            {
                var persistence =
                    new PreviewCustomerCreationPersistence(writeDb, new PreviewDatabaseIdentity("abs_creation_test", "abs_creation_test", "127.0.0.1", 5433));

                (customerId, customerNumber) =
                    await persistence.CreateIndividualWithGeneratedNumberAsync(
                        "Preview",
                        null,
                        "Authorized",
                        new DateOnly(1990, 1, 15),
                        DateOnly.FromDateTime(timestamp.UtcDateTime),
                        audit);
            }

            Assert.True(customerId > 0);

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
            Assert.Equal("Preview", savedIndividual.FirstName);
            Assert.Equal("Authorized", savedIndividual.LastName);
            Assert.Equal(1L, savedAudit.ActorId);
            Assert.Equal(audit.Reason, savedAudit.Reason);
        }
        finally
        {
            await CreationDatabaseGuard.VerifyDatabaseIdentityAsync(connection);

            await using var deleteAuthorization = new NpgsqlCommand(
                """
                DELETE FROM configuration.synthetic_data_authorizations
                WHERE dataset_code = @code
                  AND is_authorized = TRUE
                  AND authorized_by = @owner;
                """, connection);

            deleteAuthorization.Parameters.AddWithValue(
                "code", authorizationCode);
            deleteAuthorization.Parameters.AddWithValue(
                "owner", testOwner);

            Assert.Equal(1, await deleteAuthorization.ExecuteNonQueryAsync());

            await using var cleanupDb = new BankingDbContext(options);

            var ownedCustomer = await cleanupDb.Customers
                .SingleOrDefaultAsync(x =>
                    x.CustomerNumber == customerNumber);

            if (ownedCustomer is not null)
            {
                var ownedAudits = await cleanupDb.CreationAudits
                    .Where(x =>
                        x.EntityType == "CUSTOMER" &&
                        x.EntityId == ownedCustomer.CustomerId &&
                        x.CorrelationId == correlationId)
                    .ToListAsync();

                if (ownedAudits.Count != 1)
                    throw new InvalidOperationException(
                        "Cleanup refused: expected customer audit not found.");

                var ownedIndividual = await cleanupDb.IndividualCustomers
                    .SingleAsync(x =>
                        x.CustomerId == ownedCustomer.CustomerId);

                await using var transaction =
                    await cleanupDb.Database.BeginTransactionAsync();

                cleanupDb.CreationAudits.RemoveRange(ownedAudits);
                cleanupDb.IndividualCustomers.Remove(ownedIndividual);
                cleanupDb.Customers.Remove(ownedCustomer);

                await cleanupDb.SaveChangesAsync();
                await transaction.CommitAsync();
            }


        }
    }
}
