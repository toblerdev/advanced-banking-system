using ABS.Application.Interfaces;
using ABS.Application.Services;
using ABS.Domain.Constants;
using ABS.Domain.Entities;

namespace ABS.UnitTests;

public sealed class CustomerInquiryServiceTests
{
    [Fact]
    public async Task AuthorizedCustomer_ReturnsMinimizedResult()
    {
        var repository = new SpyRepository(CreateCustomer(1001));
        var scope = new FakeScope(true);
        var service = new CustomerInquiryService(repository, scope);

        var result = await service.GetByIdAsync("operator-a", 1001);

        Assert.NotNull(result);
        Assert.Equal(1001, result.CustomerId);
        Assert.Equal("CUST1001", result.CustomerNumber);
        Assert.Equal("Jane Smith", result.DisplayName);
        Assert.Equal(CustomerStatusConstants.ActiveId, result.CustomerStatusId);
        Assert.Equal(1, repository.CallCount);
    }

    [Fact]
    public async Task UnauthorizedCustomer_NeverCallsRepository()
    {
        var repository = new SpyRepository(CreateCustomer(1001));
        var service = new CustomerInquiryService(
            repository,
            new FakeScope(false));

        var result = await service.GetByIdAsync("operator-b", 1001);

        Assert.Null(result);
        Assert.Equal(0, repository.CallCount);
    }

    [Fact]
    public async Task AuthorizedButMissingCustomer_ReturnsNull()
    {
        var repository = new SpyRepository(null);
        var service = new CustomerInquiryService(
            repository,
            new FakeScope(true));

        var result = await service.GetByIdAsync("operator-a", 1001);

        Assert.Null(result);
        Assert.Equal(1, repository.CallCount);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task InvalidOperator_NeverCallsRepository(string subject)
    {
        var repository = new SpyRepository(CreateCustomer(1001));
        var service = new CustomerInquiryService(
            repository,
            new FakeScope(true));

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.GetByIdAsync(subject, 1001));

        Assert.Equal(0, repository.CallCount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task InvalidCustomerId_NeverCallsRepository(long customerId)
    {
        var repository = new SpyRepository(CreateCustomer(1001));
        var service = new CustomerInquiryService(
            repository,
            new FakeScope(true));

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => service.GetByIdAsync("operator-a", customerId));

        Assert.Equal(0, repository.CallCount);
    }

    [Fact]
    public async Task MismatchedRepositoryIdentity_IsRejected()
    {
        var repository = new SpyRepository(CreateCustomer(2001));
        var service = new CustomerInquiryService(
            repository,
            new FakeScope(true));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.GetByIdAsync("operator-a", 1001));
    }

    private static Customer CreateCustomer(long customerId)
    {
        var timestamp = new DateTimeOffset(
            2026, 12, 30, 0, 0, 0, TimeSpan.Zero);

        return Customer.ReconstituteIndividual(
            customerId,
            $"CUST{customerId}",
            CustomerTypeConstants.IndividualId,
            CustomerStatusConstants.ActiveId,
            "Jane",
            null,
            "Smith",
            new DateOnly(1990, 1, 1),
            new DateOnly(2026, 12, 30),
            timestamp,
            timestamp,
            timestamp);
    }

    private sealed class SpyRepository : ICustomerInquiryRepository
    {
        private readonly Customer? _customer;

        public int CallCount { get; private set; }

        public SpyRepository(Customer? customer)
        {
            _customer = customer;
        }

        public Task<Customer?> GetByIdAsync(
            long customerId,
            CancellationToken cancellationToken = default)
        {
            CallCount++;
            return Task.FromResult(_customer);
        }
    }

    private sealed class FakeScope : ICustomerAccessScope
    {
        private readonly bool _authorized;

        public FakeScope(bool authorized)
        {
            _authorized = authorized;
        }

        public Task<bool> CanReadCustomerAsync(
            string operatorSubject,
            long customerId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_authorized);
        }
    }
}
