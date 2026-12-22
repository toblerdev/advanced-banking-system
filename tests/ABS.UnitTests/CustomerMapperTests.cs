using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Infrastructure.Persistence.Mappers;
using ABS.Infrastructure.Persistence.Models.Customer;
using Xunit;

namespace ABS.UnitTests;

public sealed class CustomerMapperTests
{
    private static readonly DateOnly CurrentDate =
        new(2026, 12, 21);

    private static readonly DateTimeOffset Timestamp =
        new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

    private static CustomerRecord CreateValidRecord()
    {
        return new CustomerRecord
        {
            CustomerId = 1001,
            CustomerNumber = "00001234",
            CustomerTypeId = CustomerTypeConstants.IndividualId,
            CustomerStatusId = CustomerStatusConstants.PendingId,
            StatusEffectiveFrom = Timestamp,
            CreatedAt = Timestamp,
            UpdatedAt = Timestamp,
            IndividualCustomer = new IndividualCustomerRecord
            {
                CustomerId = 1001,
                FirstName = "Jane",
                MiddleName = null,
                LastName = "Smith",
                DateOfBirth = new DateOnly(1990, 5, 15)
            }
        };
    }

    [Fact]
    public void ToDomain_ReconstructsValidCustomer()
    {
        var record = CreateValidRecord();

        Customer customer = CustomerMapper.ToDomain(
            record,
            CurrentDate);

        Assert.Equal(1001, customer.CustomerId);
        Assert.Equal("00001234", customer.CustomerNumber);
        Assert.Equal(
            CustomerTypeConstants.IndividualId,
            customer.CustomerTypeId);
        Assert.Equal(
            CustomerStatusConstants.PendingId,
            customer.CustomerStatusId);
        Assert.Equal("Jane", customer.IndividualCustomer.FirstName);
        Assert.Equal("Smith", customer.IndividualCustomer.LastName);
        Assert.Equal(
            new DateOnly(1990, 5, 15),
            customer.IndividualCustomer.DateOfBirth);
    }

    [Fact]
    public void RoundTrip_PreservesCustomerInformation()
    {
        var original = CreateValidRecord();

        Customer customer = CustomerMapper.ToDomain(
            original,
            CurrentDate);

        CustomerRecord reconstructed =
            CustomerMapper.ToRecord(customer);

        Assert.Equal(original.CustomerId, reconstructed.CustomerId);
        Assert.Equal(
            original.CustomerNumber,
            reconstructed.CustomerNumber);
        Assert.Equal(
            original.CustomerStatusId,
            reconstructed.CustomerStatusId);
        Assert.Equal(
            original.StatusEffectiveFrom,
            reconstructed.StatusEffectiveFrom);
        Assert.Equal(original.CreatedAt, reconstructed.CreatedAt);
        Assert.Equal(original.UpdatedAt, reconstructed.UpdatedAt);

        Assert.NotNull(reconstructed.IndividualCustomer);

        Assert.Equal(
            reconstructed.CustomerId,
            reconstructed.IndividualCustomer.CustomerId);

        Assert.Equal(
            original.IndividualCustomer!.FirstName,
            reconstructed.IndividualCustomer.FirstName);
    }

    [Fact]
    public void ToDomain_RejectsMissingIndividualRecord()
    {
        var record = CreateValidRecord();
        record.IndividualCustomer = null;

        Assert.Throws<InvalidOperationException>(
            () => CustomerMapper.ToDomain(record, CurrentDate));
    }

    [Fact]
    public void ToDomain_RejectsMismatchedCustomerIdentity()
    {
        var record = CreateValidRecord();
        record.IndividualCustomer!.CustomerId = 2002;

        Assert.Throws<InvalidOperationException>(
            () => CustomerMapper.ToDomain(record, CurrentDate));
    }

    [Fact]
    public void ToDomain_RejectsNoncanonicalCustomerNumber()
    {
        var record = CreateValidRecord();
        record.CustomerNumber = "abc123";

        Assert.Throws<ArgumentException>(
            () => CustomerMapper.ToDomain(record, CurrentDate));
    }

    [Fact]
    public void ToDomain_RejectsFutureDateOfBirth()
    {
        var record = CreateValidRecord();
        record.IndividualCustomer!.DateOfBirth =
            CurrentDate.AddDays(1);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => CustomerMapper.ToDomain(record, CurrentDate));
    }

    [Fact]
    public void ToDomain_RejectsInvalidTimestampOrder()
    {
        var record = CreateValidRecord();
        record.UpdatedAt = Timestamp.AddMinutes(-1);

        Assert.Throws<ArgumentException>(
            () => CustomerMapper.ToDomain(record, CurrentDate));
    }

    [Fact]
    public void ToRecord_PreservesUnassignedIdentityForNewCustomer()
    {
        Customer customer = Customer.CreateIndividual(
            "00005678",
            "Jane",
            null,
            "Smith",
            new DateOnly(1990, 5, 15),
            CurrentDate,
            Timestamp);

        CustomerRecord record = CustomerMapper.ToRecord(customer);

        Assert.Equal(
            CustomerConstants.UnassignedCustomerId,
            record.CustomerId);

        Assert.Equal(
            CustomerConstants.UnassignedCustomerId,
            record.IndividualCustomer!.CustomerId);

        Assert.Equal("00005678", record.CustomerNumber);
    }
}
