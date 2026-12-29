using ABS.Application.Interfaces;
using ABS.Domain.Entities;
using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ABS.CreationPersistence.Tests;

public sealed class CustomerCreationPersistenceTests
{
    [Fact]
    [Trait("Category", "CreationDatabase")]
    public async Task CreateIndividualCustomer_PersistsCustomerDetailsAndAudit()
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
        string customerNumber = $"CT{Guid.NewGuid():N}"[..18];
        Guid correlationId = Guid.NewGuid();

        var customer = Customer.CreateIndividual(
            customerNumber,
            "Test",
            null,
            "Customer",
            new DateOnly(1990, 1, 15),
            DateOnly.FromDateTime(timestamp.UtcDateTime),
            timestamp);

        var audit = new CreationAuditContext(
            1,
            "ABS-172 isolated persistence integration test",
            correlationId,
            timestamp);

        long customerId;

        await using (var writeContext = new BankingDbContext(options))
        {
            var persistence = new EfCoreCreationPersistence(writeContext);

            customerId = await persistence.CreateIndividualCustomerAsync(
                customer,
                audit);
        }

        Assert.True(customerId > 0);

        await using var verifyContext = new BankingDbContext(options);

        var savedCustomer = await verifyContext.Customers
            .AsNoTracking()
            .SingleAsync(x => x.CustomerId == customerId);

        var savedIndividual = await verifyContext.IndividualCustomers
            .AsNoTracking()
            .SingleAsync(x => x.CustomerId == customerId);

        var savedAudit = await verifyContext.CreationAudits
            .AsNoTracking()
            .SingleAsync(x =>
                x.EntityType == "CUSTOMER" &&
                x.EntityId == customerId &&
                x.CorrelationId == correlationId);

        Assert.Equal(customer.CustomerNumber, savedCustomer.CustomerNumber);
        Assert.Equal("Test", savedIndividual.FirstName);
        Assert.Equal("Customer", savedIndividual.LastName);
        Assert.Equal(new DateOnly(1990, 1, 15), savedIndividual.DateOfBirth);

        Assert.Equal(1L, savedAudit.ActorId);
        Assert.Equal(timestamp, savedAudit.OccurredAt);
        Assert.Equal(audit.Reason, savedAudit.Reason);
    }
}
