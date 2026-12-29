using ABS.Application.Interfaces;
using ABS.Domain.Entities;
using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Persistence.Mappers;
using ABS.Infrastructure.Persistence.Models.Account;
using ABS.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;

namespace ABS.CreationPersistence.Tests;

public sealed class AccountCreationRollbackTests
{
    [Fact]
    [Trait("Category", "CreationDatabase")]
    public async Task SecondSaveFailure_RollsBackAccountRelationshipAndAudit()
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

        await using (var db = new BankingDbContext(options))
        {
            customerId = await db.Customers
                .AsNoTracking()
                .Where(x =>
                    x.CustomerTypeId == 1 &&
                    (x.CustomerStatusId == 1 || x.CustomerStatusId == 2) &&
                    x.IndividualCustomer != null)
                .Select(x => x.CustomerId)
                .FirstAsync();
        }

        AccountCreationReferenceFixture.References references;

        await using (var db = new BankingDbContext(options))
        {
            references = await AccountCreationReferenceFixture.CreateAsync(db);
        }

        try
        {
            DateTimeOffset timestamp = DateTimeOffset.UtcNow;
            Guid correlationId = Guid.NewGuid();

            string accountNumber = string.Concat(
                Guid.NewGuid().ToByteArray()
                    .Take(10)
                    .Select(x => (x % 10).ToString()));

            BankAccount account;

            await using (var db = new BankingDbContext(options))
            {
                var productRecord = await db.AccountProducts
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
                "ABS-172 account rollback integration test",
                correlationId,
                timestamp);

            var interceptor = new RejectSecondSaveInterceptor();

            var writeOptions = new DbContextOptionsBuilder<BankingDbContext>()
                .UseNpgsql(connectionString)
                .AddInterceptors(interceptor)
                .Options;

            await using (var db = new BankingDbContext(writeOptions))
            {
                var persistence = new EfCoreCreationPersistence(db);

                await Assert.ThrowsAsync<InvalidOperationException>(
                    () => persistence.CreateZeroBalanceAccountAsync(
                        account,
                        customerId,
                        references.RelationshipRoleId,
                        audit));
            }

            Assert.Equal(2, interceptor.SaveAttemptCount);
            Assert.True(interceptor.FirstSaveCompleted);
            Assert.True(interceptor.CreatedAccountId > 0);

            await using var verifyDb = new BankingDbContext(options);

            Assert.False(await verifyDb.Accounts
                .AsNoTracking()
                .AnyAsync(x =>
                    x.AccountNumber == accountNumber));

            Assert.False(await verifyDb.CustomerAccounts
                .AsNoTracking()
                .AnyAsync(x =>
                    x.AccountId == interceptor.CreatedAccountId));

            Assert.False(await verifyDb.CreationAudits
                .AsNoTracking()
                .AnyAsync(x =>
                    x.EntityType == "ACCOUNT" &&
                    x.CorrelationId == correlationId));
        }
        finally
        {
            await using var cleanupDb = new BankingDbContext(options);

            await AccountCreationReferenceFixture.CleanupAsync(
                cleanupDb,
                references);
        }
    }

    private sealed class RejectSecondSaveInterceptor : SaveChangesInterceptor
    {
        public int SaveAttemptCount { get; private set; }
        public bool FirstSaveCompleted { get; private set; }
        public long CreatedAccountId { get; private set; }

        public override async ValueTask<int> SavedChangesAsync(
            SaveChangesCompletedEventData eventData,
            int result,
            CancellationToken cancellationToken = default)
        {
            if (SaveAttemptCount == 1 && eventData.Context is not null)
            {
                FirstSaveCompleted = true;

                CreatedAccountId = eventData.Context.ChangeTracker
                    .Entries<AccountRecord>()
                    .Single()
                    .Entity.AccountId;
            }

            return await base.SavedChangesAsync(
                eventData,
                result,
                cancellationToken);
        }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            SaveAttemptCount++;

            if (SaveAttemptCount == 2)
            {
                throw new InvalidOperationException(
                    "Simulated relationship and audit persistence failure.");
            }

            return base.SavingChangesAsync(
                eventData,
                result,
                cancellationToken);
        }
    }
}
