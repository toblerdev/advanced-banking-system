using ABS.Application.Interfaces;
using ABS.Domain.Entities;
using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Persistence.Mappers;
using ABS.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ABS.CreationPersistence.Tests;

public sealed class AccountCreationPersistenceTests
{
    [Fact]
    [Trait("Category", "CreationDatabase")]
    public async Task CreateZeroBalanceAccount_PersistsAccountRelationshipAndAudit()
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

        long customerId;

        await using (var customerContext = new BankingDbContext(options))
        {
            customerId = await customerContext.Customers
                .AsNoTracking()
                .Where(x =>
                    x.CustomerTypeId == 1 &&
                    (x.CustomerStatusId == 1 || x.CustomerStatusId == 2) &&
                    x.IndividualCustomer != null)
                .Select(x => x.CustomerId)
                .FirstAsync();
        }

        AccountCreationReferenceFixture.References references;

        await using (var fixtureContext = new BankingDbContext(options))
        {
            references =
                await AccountCreationReferenceFixture.CreateAsync(fixtureContext);
        }

        DateTimeOffset timestamp = DateTimeOffset.UtcNow;
        Guid correlationId = Guid.NewGuid();
        string accountNumber = string.Concat(
            Guid.NewGuid().ToByteArray()
                .Take(10)
                .Select(x => (x % 10).ToString()));

        BankAccount account;

        await using (var productContext = new BankingDbContext(options))
        {
            var productRecord = await productContext.AccountProducts
                .AsNoTracking()
                .Include(x => x.Currency)
                .SingleAsync(x =>
                    x.AccountProductId == references.AccountProductId);

            account = BankAccount.Create(
                accountNumber,
                AccountProductMapper.ToDomain(productRecord),
                timestamp);
        }

        var audit = new CreationAuditContext(
            1,
            "ABS-172 account creation integration test",
            correlationId,
            timestamp);

        long? accountId = null;

        try
        {
            await using (var writeContext = new BankingDbContext(options))
            {
                var persistence = new EfCoreCreationPersistence(writeContext);

                accountId = await persistence.CreateZeroBalanceAccountAsync(
                    account,
                    customerId,
                    references.RelationshipRoleId,
                    audit);
            }

            Assert.True(accountId > 0);

            await using var verifyContext = new BankingDbContext(options);

            var savedAccount = await verifyContext.Accounts
                .AsNoTracking()
                .SingleAsync(x => x.AccountId == accountId);

            var savedRelationship = await verifyContext.CustomerAccounts
                .AsNoTracking()
                .SingleAsync(x => x.AccountId == accountId);

            var savedAudit = await verifyContext.CreationAudits
                .AsNoTracking()
                .SingleAsync(x =>
                    x.EntityType == "ACCOUNT" &&
                    x.EntityId == accountId &&
                    x.CorrelationId == correlationId);

            Assert.Equal(accountNumber, savedAccount.AccountNumber);
            Assert.Equal(0.00m, savedAccount.CurrentBalance);
            Assert.Equal(references.AccountProductId, savedAccount.AccountProductId);
            Assert.Equal(customerId, savedRelationship.CustomerId);
            Assert.Equal(
                references.RelationshipRoleId,
                savedRelationship.RelationshipRoleId);
            Assert.Equal(timestamp, savedAudit.OccurredAt);
            Assert.Equal(audit.Reason, savedAudit.Reason);
        }
        finally
        {
            await using var cleanupContext = new BankingDbContext(options);

            // Verify the database identity before performing deletions.
            await using (var connection = new NpgsqlConnection(connectionString))
            {
                await connection.OpenAsync();
                await CreationDatabaseGuard.VerifyDatabaseIdentityAsync(connection);
            }

            var ownedAccount = await cleanupContext.Accounts
                .SingleOrDefaultAsync(x =>
                    x.AccountNumber == accountNumber &&
                    x.AccountProductId == references.AccountProductId);

            if (ownedAccount is not null)
            {
                var ownedAudits = await cleanupContext.CreationAudits
                    .Where(x =>
                        x.EntityType == "ACCOUNT" &&
                        x.EntityId == ownedAccount.AccountId &&
                        x.CorrelationId == correlationId)
                    .ToListAsync();

                if (ownedAudits.Count != 1)
                {
                    throw new InvalidOperationException(
                        "Cleanup refused: expected account audit not found.");
                }

                var relationships = await cleanupContext.CustomerAccounts
                    .Where(x =>
                        x.AccountId == ownedAccount.AccountId &&
                        x.CustomerId == customerId &&
                        x.RelationshipRoleId == references.RelationshipRoleId)
                    .ToListAsync();

                if (relationships.Count != 1)
                {
                    throw new InvalidOperationException(
                        "Cleanup refused: expected relationship not found.");
                }

                await using var transaction =
                    await cleanupContext.Database.BeginTransactionAsync();

                cleanupContext.CreationAudits.RemoveRange(ownedAudits);
                cleanupContext.CustomerAccounts.RemoveRange(relationships);
                cleanupContext.Accounts.Remove(ownedAccount);

                await cleanupContext.SaveChangesAsync();
                await transaction.CommitAsync();
            }

            await AccountCreationReferenceFixture.CleanupAsync(
                cleanupContext,
                references);
        }
    }
}
