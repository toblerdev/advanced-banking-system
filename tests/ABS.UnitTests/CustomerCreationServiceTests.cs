using ABS.Application.Interfaces;
using ABS.Application.Services;
using ABS.Domain.Entities;

namespace ABS.UnitTests;

public sealed class CustomerCreationServiceTests
{
    private static readonly DateOnly Today = new(2026, 12, 30);
    private static readonly DateOnly BirthDate = new(1990, 5, 15);

    private static CreationAuditContext ValidAudit() =>
        new(
            actorId: 101,
            reason: "Authorized preview customer creation",
            correlationId: Guid.NewGuid(),
            occurredAt: new DateTimeOffset(
                2026, 12, 30, 2, 0, 0, TimeSpan.Zero));

    [Fact]
    public async Task ValidCustomer_DelegatesToPersistence()
    {
        var persistence = new FakeCreationPersistence
        {
            CustomerIdToReturn = 5001
        };

        var service = new CustomerCreationService(persistence);
        var audit = ValidAudit();

        long customerId = await service.CreateIndividualAsync(
            "CUST5001",
            "Jane",
            null,
            "Smith",
            BirthDate,
            Today,
            audit);

        Assert.Equal(5001L, customerId);
        Assert.Equal(1, persistence.CustomerCreationCalls);
        Assert.NotNull(persistence.LastCustomer);
        Assert.Same(audit, persistence.LastAudit);
        Assert.Equal("CUST5001", persistence.LastCustomer.CustomerNumber);
    }

    [Theory]
    [InlineData("", "Jane", "Smith")]
    [InlineData("CUST5001", "", "Smith")]
    [InlineData("CUST5001", "Jane", "")]
    public async Task InvalidCustomerData_DoesNotPersist(
        string customerNumber,
        string firstName,
        string lastName)
    {
        var persistence = new FakeCreationPersistence();
        var service = new CustomerCreationService(persistence);

        await Assert.ThrowsAnyAsync<ArgumentException>(() =>
            service.CreateIndividualAsync(
                customerNumber,
                firstName,
                null,
                lastName,
                BirthDate,
                Today,
                ValidAudit()));

        Assert.Equal(0, persistence.CustomerCreationCalls);
    }

    [Fact]
    public async Task FutureBirthDate_DoesNotPersist()
    {
        var persistence = new FakeCreationPersistence();
        var service = new CustomerCreationService(persistence);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            service.CreateIndividualAsync(
                "CUST5001",
                "Jane",
                null,
                "Smith",
                Today.AddDays(1),
                Today,
                ValidAudit()));

        Assert.Equal(0, persistence.CustomerCreationCalls);
    }

    [Fact]
    public async Task MissingAudit_DoesNotPersist()
    {
        var persistence = new FakeCreationPersistence();
        var service = new CustomerCreationService(persistence);

        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            service.CreateIndividualAsync(
                "CUST5001",
                "Jane",
                null,
                "Smith",
                BirthDate,
                Today,
                null!));

        Assert.Equal(0, persistence.CustomerCreationCalls);
    }

    [Fact]
    public async Task Cancellation_DoesNotPersist()
    {
        var persistence = new FakeCreationPersistence();
        var service = new CustomerCreationService(persistence);

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            service.CreateIndividualAsync(
                "CUST5001",
                "Jane",
                null,
                "Smith",
                BirthDate,
                Today,
                ValidAudit(),
                cancellation.Token));

        Assert.Equal(0, persistence.CustomerCreationCalls);
    }

    [Fact]
    public void MissingPersistence_IsRejected()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new CustomerCreationService(null!));
    }

    private sealed class FakeCreationPersistence : ICreationPersistence
    {
        public long CustomerIdToReturn { get; set; } = 5001;
        public int CustomerCreationCalls { get; private set; }
        public Customer? LastCustomer { get; private set; }
        public CreationAuditContext? LastAudit { get; private set; }

        public Task<long> CreateIndividualCustomerAsync(
            Customer customer,
            CreationAuditContext audit,
            CancellationToken cancellationToken = default)
        {
            CustomerCreationCalls++;
            LastCustomer = customer;
            LastAudit = audit;

            return Task.FromResult(CustomerIdToReturn);
        }

        public Task<long> CreateZeroBalanceAccountAsync(
            BankAccount account,
            long primaryCustomerId,
            long primaryRelationshipRoleId,
            CreationAuditContext audit,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException(
                "Account creation is outside these tests.");
        }
    }
}
