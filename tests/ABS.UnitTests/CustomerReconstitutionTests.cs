using ABS.Domain.Constants;
using ABS.Domain.Entities;
using Xunit;

namespace ABS.UnitTests;

public class CustomerReconstitutionTests
{
    private const long CustomerId = 4201L;

    private const string CustomerNumber = "0012-AB_9";

    private static readonly DateOnly CurrentDate =
        new(2026, 12, 8);

    private static readonly DateOnly DateOfBirth =
        new(1985, 6, 15);

    private static readonly DateTimeOffset CreatedAt =
        new(2026, 12, 8, 8, 0, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset StatusEffectiveFrom =
        new(2026, 12, 9, 4, 0, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset UpdatedAt =
        new(2026, 12, 10, 10, 0, 0, TimeSpan.Zero);

    private static Customer RestoreCustomer(
        long customerId = CustomerId,
        string customerNumber = CustomerNumber,
        long customerStatusId = CustomerStatusConstants.ActiveId,
        string? middleName = "Michael",
        DateOnly? dateOfBirth = null,
        DateTimeOffset? statusEffectiveFrom = null,
        DateTimeOffset? createdAt = null,
        DateTimeOffset? updatedAt = null)
    {
        return Customer.ReconstituteIndividual(
            customerId,
            customerNumber,
            CustomerTypeConstants.IndividualId,
            customerStatusId,
            "John",
            middleName,
            "Smith",
            dateOfBirth ?? DateOfBirth,
            CurrentDate,
            statusEffectiveFrom ?? StatusEffectiveFrom,
            createdAt ?? CreatedAt,
            updatedAt ?? UpdatedAt);
    }

    [Fact]
    public void ReconstituteIndividual_RestoresCompleteAggregate()
    {
        Customer customer = RestoreCustomer();

        Assert.Equal(CustomerId, customer.CustomerId);
        Assert.Equal(CustomerNumber, customer.CustomerNumber);

        Assert.Equal(
            CustomerTypeConstants.IndividualId,
            customer.CustomerTypeId);

        Assert.Equal(
            CustomerStatusConstants.ActiveId,
            customer.CustomerStatusId);

        Assert.Equal(CreatedAt, customer.CreatedAt);

        Assert.Equal(
            StatusEffectiveFrom,
            customer.StatusEffectiveFrom);

        Assert.Equal(UpdatedAt, customer.UpdatedAt);

        IndividualCustomer individual =
            customer.IndividualCustomer;

        Assert.NotNull(individual);
        Assert.Equal(CustomerId, individual.CustomerId);
        Assert.Equal("John", individual.FirstName);
        Assert.Equal("Michael", individual.MiddleName);
        Assert.Equal("Smith", individual.LastName);
        Assert.Equal(DateOfBirth, individual.DateOfBirth);
    }

    [Theory]
    [InlineData(1L)]
    [InlineData(4201L)]
    [InlineData(long.MaxValue)]
    public void ReconstituteIndividual_PreservesAuthoritativeIdentity(
        long customerId)
    {
        Customer customer = RestoreCustomer(
            customerId: customerId);

        Assert.Equal(customerId, customer.CustomerId);

        Assert.Equal(
            customerId,
            customer.IndividualCustomer.CustomerId);
    }

    [Theory]
    [InlineData(CustomerStatusConstants.PendingId)]
    [InlineData(CustomerStatusConstants.ActiveId)]
    [InlineData(CustomerStatusConstants.InactiveId)]
    [InlineData(CustomerStatusConstants.DeceasedId)]
    public void ReconstituteIndividual_PreservesSupportedStatus(
        long customerStatusId)
    {
        Customer customer = RestoreCustomer(
            customerStatusId: customerStatusId);

        Assert.Equal(
            customerStatusId,
            customer.CustomerStatusId);

        Assert.Equal(
            StatusEffectiveFrom,
            customer.StatusEffectiveFrom);

        Assert.Equal(CreatedAt, customer.CreatedAt);
        Assert.Equal(UpdatedAt, customer.UpdatedAt);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("0012-AB_9")]
    [InlineData("ABCDEFGHIJKLMNOPQRST")]
    [InlineData("-_")]
    public void ReconstituteIndividual_PreservesCanonicalCustomerNumber(
        string customerNumber)
    {
        Customer customer = RestoreCustomer(
            customerNumber: customerNumber);

        Assert.Equal(
            customerNumber,
            customer.CustomerNumber);
    }

    [Fact]
    public void ReconstituteIndividual_AcceptsNullMiddleName()
    {
        Customer customer = RestoreCustomer(
            middleName: null);

        Assert.Null(
            customer.IndividualCustomer.MiddleName);
    }

    [Theory]
    [InlineData(1, 1, 2)]
    [InlineData(2000, 2, 29)]
    [InlineData(2026, 12, 8)]
    public void ReconstituteIndividual_AcceptsValidDateOfBirth(
        int year,
        int month,
        int day)
    {
        DateOnly dateOfBirth = new(year, month, day);

        Customer customer = RestoreCustomer(
            dateOfBirth: dateOfBirth);

        Assert.Equal(
            dateOfBirth,
            customer.IndividualCustomer.DateOfBirth);
    }

    [Fact]
    public void ReconstituteIndividual_NormalizesEachTimestampToUtc()
    {
        DateTimeOffset suppliedCreatedAt =
            CreatedAt.ToOffset(TimeSpan.FromHours(8));

        DateTimeOffset suppliedStatusEffectiveFrom =
            StatusEffectiveFrom.ToOffset(TimeSpan.FromHours(-5));

        DateTimeOffset suppliedUpdatedAt =
            UpdatedAt.ToOffset(TimeSpan.FromMinutes(570));

        Customer customer = RestoreCustomer(
            createdAt: suppliedCreatedAt,
            statusEffectiveFrom: suppliedStatusEffectiveFrom,
            updatedAt: suppliedUpdatedAt);

        Assert.Equal(CreatedAt, customer.CreatedAt);

        Assert.Equal(
            StatusEffectiveFrom,
            customer.StatusEffectiveFrom);

        Assert.Equal(UpdatedAt, customer.UpdatedAt);

        Assert.Equal(
            TimeSpan.Zero,
            customer.CreatedAt.Offset);

        Assert.Equal(
            TimeSpan.Zero,
            customer.StatusEffectiveFrom.Offset);

        Assert.Equal(
            TimeSpan.Zero,
            customer.UpdatedAt.Offset);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void ReconstituteIndividual_AcceptsEqualTimestampBoundaries(
        bool creationEqualsStatus,
        bool statusEqualsUpdate)
    {
        DateTimeOffset createdAt = CreatedAt;

        DateTimeOffset statusEffectiveFrom =
            creationEqualsStatus
                ? createdAt
                : StatusEffectiveFrom;

        DateTimeOffset updatedAt =
            statusEqualsUpdate
                ? statusEffectiveFrom
                : UpdatedAt;

        Customer customer = RestoreCustomer(
            createdAt: createdAt.ToOffset(
                TimeSpan.FromHours(8)),
            statusEffectiveFrom: statusEffectiveFrom.ToOffset(
                TimeSpan.FromHours(-5)),
            updatedAt: updatedAt.ToOffset(
                TimeSpan.FromHours(2)));

        Assert.Equal(createdAt, customer.CreatedAt);

        Assert.Equal(
            statusEffectiveFrom,
            customer.StatusEffectiveFrom);

        Assert.Equal(updatedAt, customer.UpdatedAt);

        Assert.Equal(
            TimeSpan.Zero,
            customer.CreatedAt.Offset);

        Assert.Equal(
            TimeSpan.Zero,
            customer.StatusEffectiveFrom.Offset);

        Assert.Equal(
            TimeSpan.Zero,
            customer.UpdatedAt.Offset);
    }

    [Fact]
    public void ReconstituteIndividual_PreservesTimestampPrecision()
    {
        DateTimeOffset createdAt = CreatedAt.AddTicks(1);

        DateTimeOffset statusEffectiveFrom =
            StatusEffectiveFrom.AddTicks(3);

        DateTimeOffset updatedAt = UpdatedAt.AddTicks(7);

        Customer customer = RestoreCustomer(
            createdAt: createdAt,
            statusEffectiveFrom: statusEffectiveFrom,
            updatedAt: updatedAt);

        Assert.Equal(createdAt, customer.CreatedAt);

        Assert.Equal(
            statusEffectiveFrom,
            customer.StatusEffectiveFrom);

        Assert.Equal(updatedAt, customer.UpdatedAt);
    }

    [Fact]
    public void ReconstituteIndividual_AcceptsFutureTimestamps()
    {
        DateTimeOffset createdAt =
            new(2099, 1, 1, 8, 0, 0, TimeSpan.Zero);

        DateTimeOffset statusEffectiveFrom =
            createdAt.AddDays(1);

        DateTimeOffset updatedAt =
            createdAt.AddDays(2);

        Customer customer = RestoreCustomer(
            createdAt: createdAt,
            statusEffectiveFrom: statusEffectiveFrom,
            updatedAt: updatedAt);

        Assert.Equal(createdAt, customer.CreatedAt);

        Assert.Equal(
            statusEffectiveFrom,
            customer.StatusEffectiveFrom);

        Assert.Equal(updatedAt, customer.UpdatedAt);
    }

    [Fact]
    public void ReconstituteIndividual_AcceptsMinimumNondefaultTimestamp()
    {
        DateTimeOffset timestamp =
            DateTimeOffset.MinValue.AddTicks(1);

        Customer customer = RestoreCustomer(
            createdAt: timestamp,
            statusEffectiveFrom: timestamp,
            updatedAt: timestamp);

        Assert.Equal(timestamp, customer.CreatedAt);

        Assert.Equal(
            timestamp,
            customer.StatusEffectiveFrom);

        Assert.Equal(timestamp, customer.UpdatedAt);
    }

    [Fact]
    public void ReconstituteIndividual_CreatesIndependentAggregates()
    {
        Customer firstCustomer = RestoreCustomer();

        Customer secondCustomer = RestoreCustomer();

        Assert.NotSame(firstCustomer, secondCustomer);

        Assert.NotSame(
            firstCustomer.IndividualCustomer,
            secondCustomer.IndividualCustomer);

        Assert.Equal(
            firstCustomer.CustomerId,
            secondCustomer.CustomerId);

        Assert.Equal(
            firstCustomer.CustomerNumber,
            secondCustomer.CustomerNumber);
    }

    [Fact]
    public void CreationAndReconstitution_ProduceIndependentAggregates()
    {
        Customer createdCustomer = Customer.CreateIndividual(
            CustomerNumber,
            "John",
            "Michael",
            "Smith",
            DateOfBirth,
            CurrentDate,
            CreatedAt);

        Customer restoredCustomer = RestoreCustomer();

        Assert.NotSame(createdCustomer, restoredCustomer);

        Assert.NotSame(
            createdCustomer.IndividualCustomer,
            restoredCustomer.IndividualCustomer);

        Assert.Equal(
            0L,
            createdCustomer.CustomerId);

        Assert.Equal(
            0L,
            createdCustomer.IndividualCustomer.CustomerId);

        Assert.Equal(
            CustomerId,
            restoredCustomer.CustomerId);

        Assert.Equal(
            CustomerId,
            restoredCustomer.IndividualCustomer.CustomerId);

        Assert.Equal(
            CustomerStatusConstants.PendingId,
            createdCustomer.CustomerStatusId);

        Assert.Equal(
            CustomerStatusConstants.ActiveId,
            restoredCustomer.CustomerStatusId);
    }
}
