
using ABS.Domain.Constants;
using ABS.Domain.Entities;
using Xunit;

namespace ABS.UnitTests;

public class CustomerTests
{
    private static readonly DateOnly CurrentDate =
        new(2026, 12, 8);

    private static readonly DateOnly DateOfBirth =
        new(1985, 6, 15);

    private static readonly DateTimeOffset Timestamp =
        new(2026, 12, 8, 8, 0, 0, TimeSpan.Zero);

    private static Customer CreateCustomer(
        string customerNumber = "C0001001")
    {
        return Customer.CreateIndividual(
            customerNumber,
            "John",
            "Michael",
            "Smith",
            DateOfBirth,
            CurrentDate,
            Timestamp);
    }

    [Fact]
    public void CreateIndividual_WithValidData_CreatesCustomer()
    {
        Customer customer = CreateCustomer();

        Assert.NotNull(customer);
        Assert.Equal("C0001001", customer.CustomerNumber);
    }

    [Fact]
    public void CreateIndividual_AssignsIndividualCustomerType()
    {
        Customer customer = CreateCustomer();

        Assert.Equal(
            CustomerTypeConstants.IndividualId,
            customer.CustomerTypeId);
    }

    [Fact]
    public void CreateIndividual_AssignsPendingCustomerStatus()
    {
        Customer customer = CreateCustomer();

        Assert.Equal(
            CustomerStatusConstants.PendingId,
            customer.CustomerStatusId);
    }

    [Fact]
    public void CreateIndividual_InitializesUnassignedCustomerId()
    {
        Customer customer = CreateCustomer();

        Assert.Equal(0L, customer.CustomerId);
    }

    [Fact]
    public void CreateIndividual_CreatesMatchingIndividualSubtype()
    {
        Customer customer = CreateCustomer();

        Assert.NotNull(customer.IndividualCustomer);

        Assert.Equal(
            customer.CustomerId,
            customer.IndividualCustomer.CustomerId);
    }

    [Fact]
    public void CreateIndividual_PreservesIndividualCustomerDetails()
    {
        Customer customer = CreateCustomer();

        IndividualCustomer individual =
            customer.IndividualCustomer;

        Assert.Equal("John", individual.FirstName);
        Assert.Equal("Michael", individual.MiddleName);
        Assert.Equal("Smith", individual.LastName);
        Assert.Equal(DateOfBirth, individual.DateOfBirth);
    }

    [Fact]
    public void CreateIndividual_InitializesAllTimestamps()
    {
        Customer customer = CreateCustomer();

        Assert.Equal(Timestamp, customer.CreatedAt);
        Assert.Equal(Timestamp, customer.UpdatedAt);
        Assert.Equal(Timestamp, customer.StatusEffectiveFrom);
    }

    [Fact]
    public void CreateIndividual_NormalizesTimestampsToUtc()
    {
        var localTimestamp = new DateTimeOffset(
            2026, 12, 8, 16, 0, 0,
            TimeSpan.FromHours(8));

        Customer customer = Customer.CreateIndividual(
            "C0001001",
            "John",
            null,
            "Smith",
            DateOfBirth,
            CurrentDate,
            localTimestamp);

        DateTimeOffset expectedTimestamp =
            localTimestamp.ToUniversalTime();

        Assert.Equal(expectedTimestamp, customer.CreatedAt);
        Assert.Equal(expectedTimestamp, customer.UpdatedAt);

        Assert.Equal(
            expectedTimestamp,
            customer.StatusEffectiveFrom);

        Assert.Equal(TimeSpan.Zero, customer.CreatedAt.Offset);
        Assert.Equal(TimeSpan.Zero, customer.UpdatedAt.Offset);

        Assert.Equal(
            TimeSpan.Zero,
            customer.StatusEffectiveFrom.Offset);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public void CreateIndividual_WithMissingCustomerNumber_Throws(
        string? customerNumber)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => CreateCustomer(customerNumber!));

        Assert.Equal("customerNumber", exception.ParamName);
    }

    [Fact]
    public void CreateIndividual_TrimsCustomerNumber()
    {
        Customer customer = CreateCustomer("  C0001001  ");

        Assert.Equal("C0001001", customer.CustomerNumber);
    }

    [Fact]
    public void CreateIndividual_AcceptsMaximumLengthCustomerNumber()
    {
        string customerNumber = new('1', 20);

        Customer customer = CreateCustomer(customerNumber);

        Assert.Equal(customerNumber, customer.CustomerNumber);
    }

    [Theory]
    [InlineData("ab-001", "AB-001")]
    [InlineData("  0001_ab-9  ", "0001_AB-9")]
    [InlineData("a", "A")]
    [InlineData("0000001", "0000001")]
    [InlineData("abcdefghijklmnopqrst", "ABCDEFGHIJKLMNOPQRST")]
    [InlineData(" -_ ", "-_")]
    public void CreateIndividual_NormalizesAsciiCustomerNumber(
        string customerNumber,
        string expectedCustomerNumber)
    {
        Customer customer = CreateCustomer(customerNumber);

        Assert.Equal(
            expectedCustomerNumber,
            customer.CustomerNumber);
    }

    [Theory]
    [InlineData("AB 123")]
    [InlineData("AB.123")]
    [InlineData("AB/123")]
    [InlineData("AB+123")]
    [InlineData("AB\t123")]
    [InlineData("AB\n123")]
    [InlineData("AB:123")]
    public void CreateIndividual_RejectsInvalidAsciiCustomerNumber(
        string customerNumber)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => CreateCustomer(customerNumber));

        Assert.Equal("customerNumber", exception.ParamName);
    }

    [Fact]
    public void CreateIndividual_WithDefaultTimestamp_PreservesExistingBehavior()
    {
        Customer customer = Customer.CreateIndividual(
            "C0001001",
            "John",
            null,
            "Smith",
            DateOfBirth,
            CurrentDate,
            default(DateTimeOffset));

        Assert.Equal(
            DateTimeOffset.MinValue,
            customer.CreatedAt);

        Assert.Equal(
            DateTimeOffset.MinValue,
            customer.StatusEffectiveFrom);

        Assert.Equal(
            DateTimeOffset.MinValue,
            customer.UpdatedAt);
    }

    [Fact]
    public void CreateIndividual_RejectsOversizedCustomerNumber()
    {
        string customerNumber = new('1', 21);

        var exception = Assert.Throws<ArgumentException>(
            () => CreateCustomer(customerNumber));

        Assert.Equal("customerNumber", exception.ParamName);
    }
}
