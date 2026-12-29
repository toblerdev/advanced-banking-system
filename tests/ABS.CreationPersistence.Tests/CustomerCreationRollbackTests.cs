using ABS.Application.Interfaces;
using ABS.Domain.Entities;
using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;

namespace ABS.CreationPersistence.Tests;

public sealed class CustomerCreationRollbackTests
{
    [Fact]
    [Trait("Category", "CreationDatabase")]
    public async Task AuditSaveFailure_RollsBackCustomerAndIndividual()
    {
        string connectionString =
            CreationDatabaseGuard.GetApprovedConnectionString();

        await using (var connection = new NpgsqlConnection(connectionString))
        {
            await connection.OpenAsync();
            await CreationDatabaseGuard.VerifyDatabaseIdentityAsync(connection);
        }

        var interceptor = new RejectSecondSaveInterceptor();

        var writeOptions = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql(connectionString)
            .AddInterceptors(interceptor)
            .Options;

        var verifyOptions = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        DateTimeOffset timestamp = DateTimeOffset.UtcNow;
        string customerNumber = $"RB{Guid.NewGuid():N}"[..18];
        Guid correlationId = Guid.NewGuid();

        var customer = Customer.CreateIndividual(
            customerNumber,
            "Rollback",
            null,
            "Test",
            new DateOnly(1990, 1, 15),
            DateOnly.FromDateTime(timestamp.UtcDateTime),
            timestamp);

        var audit = new CreationAuditContext(
            1,
            "ABS-172 rollback integration test",
            correlationId,
            timestamp);

        await using (var writeContext = new BankingDbContext(writeOptions))
        {
            var persistence = new EfCoreCreationPersistence(writeContext);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => persistence.CreateIndividualCustomerAsync(
                    customer,
                    audit));
        }

        Assert.Equal(2, interceptor.SaveAttemptCount);
        Assert.True(interceptor.FirstSaveCompleted);
        Assert.True(interceptor.CreatedCustomerId > 0);

        await using var verifyContext = new BankingDbContext(verifyOptions);

        Assert.False(await verifyContext.IndividualCustomers
            .AsNoTracking()
            .AnyAsync(x => x.CustomerId == interceptor.CreatedCustomerId));

        Assert.False(await verifyContext.Customers
            .AsNoTracking()
            .AnyAsync(x => x.CustomerNumber == customer.CustomerNumber));

        Assert.False(await verifyContext.CreationAudits
            .AsNoTracking()
            .AnyAsync(x => x.CorrelationId == correlationId));
    }

    private sealed class RejectSecondSaveInterceptor : SaveChangesInterceptor
    {
        public int SaveAttemptCount { get; private set; }
        public bool FirstSaveCompleted { get; private set; }
        public long CreatedCustomerId { get; private set; }

        public override async ValueTask<int> SavedChangesAsync(
            SaveChangesCompletedEventData eventData,
            int result,
            CancellationToken cancellationToken = default)
        {
            if (SaveAttemptCount == 1 && eventData.Context is not null)
            {
                FirstSaveCompleted = true;
                CreatedCustomerId = eventData.Context.ChangeTracker
                    .Entries<ABS.Infrastructure.Persistence.Models.Customer.CustomerRecord>()
                    .Single()
                    .Entity.CustomerId;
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
                    "Simulated audit persistence failure.");
            }

            return base.SavingChangesAsync(
                eventData,
                result,
                cancellationToken);
        }
    }
}
