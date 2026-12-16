using ABS.Domain.Constants;
using ABS.Domain.Entities;
using Xunit;

namespace ABS.UnitTests;

public class CustomerReconstitutionValidationTests
{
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
        long customerId = 4201L,
        string? customerNumber = "0012-AB_9",
        long customerTypeId = CustomerTypeConstants.IndividualId,
        long customerStatusId = CustomerStatusConstants.ActiveId,
        string? firstName = "John",
        string? middleName = "Michael",
        string? lastName = "Smith",
        DateOnly? dateOfBirth = null,
        DateOnly? currentDate = null,
        DateTimeOffset? statusEffectiveFrom = null,
        DateTimeOffset? createdAt = null,
        DateTimeOffset? updatedAt = null)
    {
        return Customer.ReconstituteIndividual(
            customerId,
            customerNumber!,
            customerTypeId,
            customerStatusId,
            firstName!,
            middleName,
            lastName!,
            dateOfBirth ?? DateOfBirth,
            currentDate ?? CurrentDate,
            statusEffectiveFrom ?? StatusEffectiveFrom,
            createdAt ?? CreatedAt,
            updatedAt ?? UpdatedAt);
    }

    private static Customer RestoreWithName(
        string fieldName,
        string? value)
    {
        return fieldName switch
        {
            "firstName" =>
                RestoreCustomer(firstName: value),

            "middleName" =>
                RestoreCustomer(middleName: value),

            "lastName" =>
                RestoreCustomer(lastName: value),

            _ => throw new ArgumentOutOfRangeException(
                nameof(fieldName))
        };
    }

    private static Customer RestoreWithTimestamp(
        string fieldName,
        DateTimeOffset value)
    {
        return fieldName switch
        {
            "createdAt" =>
                RestoreCustomer(createdAt: value),

            "statusEffectiveFrom" =>
                RestoreCustomer(statusEffectiveFrom: value),

            "updatedAt" =>
                RestoreCustomer(updatedAt: value),

            _ => throw new ArgumentOutOfRangeException(
                nameof(fieldName))
        };
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(long.MinValue)]
    public void ReconstituteIndividual_RejectsInvalidCustomerId(
        long customerId)
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => RestoreCustomer(
                    customerId: customerId));

        Assert.Equal("customerId", exception.ParamName);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(2L)]
    [InlineData(3L)]
    [InlineData(long.MaxValue)]
    public void ReconstituteIndividual_RejectsUnsupportedCustomerType(
        long customerTypeId)
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => RestoreCustomer(
                    customerTypeId: customerTypeId));

        Assert.Equal("customerTypeId", exception.ParamName);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(5L)]
    [InlineData(long.MinValue)]
    [InlineData(long.MaxValue)]
    public void ReconstituteIndividual_RejectsUnsupportedCustomerStatus(
        long customerStatusId)
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => RestoreCustomer(
                    customerStatusId: customerStatusId));

        Assert.Equal("customerStatusId", exception.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    [InlineData("ab-001")]
    [InlineData("Ab-001")]
    [InlineData(" AB-001")]
    [InlineData("AB-001 ")]
    [InlineData("AB-001\n")]
    [InlineData("AB 001")]
    [InlineData("AB.001")]
    [InlineData("ABCDEFGHIJKLMNOPQRSTU")]
    [InlineData("\u00C4B-001")]
    public void ReconstituteIndividual_RejectsInvalidCustomerNumber(
        string? customerNumber)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => RestoreCustomer(
                customerNumber: customerNumber));

        Assert.Equal("customerNumber", exception.ParamName);
    }

    [Theory]
    [InlineData("firstName", null)]
    [InlineData("firstName", "")]
    [InlineData("firstName", " ")]
    [InlineData("firstName", "\t")]
    [InlineData("firstName", " John")]
    [InlineData("firstName", "John ")]
    [InlineData("lastName", null)]
    [InlineData("lastName", "")]
    [InlineData("lastName", " ")]
    [InlineData("lastName", "\t")]
    [InlineData("lastName", " Smith")]
    [InlineData("lastName", "Smith ")]
    public void ReconstituteIndividual_RejectsInvalidRequiredName(
        string fieldName,
        string? value)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => RestoreWithName(fieldName, value));

        Assert.Equal(fieldName, exception.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    [InlineData(" Michael")]
    [InlineData("Michael ")]
    public void ReconstituteIndividual_RejectsNoncanonicalMiddleName(
        string middleName)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => RestoreCustomer(
                middleName: middleName));

        Assert.Equal("middleName", exception.ParamName);
    }

    [Theory]
    [InlineData("firstName")]
    [InlineData("middleName")]
    [InlineData("lastName")]
    public void ReconstituteIndividual_RejectsOversizedName(
        string fieldName)
    {
        string oversizedName = new('A', 101);

        var exception = Assert.Throws<ArgumentException>(
            () => RestoreWithName(
                fieldName,
                oversizedName));

        Assert.Equal(fieldName, exception.ParamName);
    }

    [Theory]
    [InlineData(1, 1, 1)]
    [InlineData(2026, 12, 9)]
    [InlineData(9999, 12, 31)]
    public void ReconstituteIndividual_RejectsInvalidDateOfBirth(
        int year,
        int month,
        int day)
    {
        DateOnly dateOfBirth = new(year, month, day);

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => RestoreCustomer(
                    dateOfBirth: dateOfBirth));

        Assert.Equal("dateOfBirth", exception.ParamName);
    }

    [Fact]
    public void ReconstituteIndividual_RejectsDefaultCurrentDate()
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => RestoreCustomer(
                    currentDate: default(DateOnly)));

        Assert.Equal("currentDate", exception.ParamName);
    }

    [Theory]
    [InlineData("createdAt", false)]
    [InlineData("createdAt", true)]
    [InlineData("statusEffectiveFrom", false)]
    [InlineData("statusEffectiveFrom", true)]
    [InlineData("updatedAt", false)]
    [InlineData("updatedAt", true)]
    public void ReconstituteIndividual_RejectsMinimumTimestamp(
        string fieldName,
        bool useNonzeroOffset)
    {
        DateTimeOffset timestamp =
            useNonzeroOffset
                ? DateTimeOffset.MinValue.ToOffset(
                    TimeSpan.FromHours(8))
                : default(DateTimeOffset);

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => RestoreWithTimestamp(
                    fieldName,
                    timestamp));

        Assert.Equal(fieldName, exception.ParamName);
    }

    [Theory]
    [InlineData("statusEffectiveFrom", false)]
    [InlineData("statusEffectiveFrom", true)]
    [InlineData("updatedAt", false)]
    [InlineData("updatedAt", true)]
    public void ReconstituteIndividual_RejectsInvalidTimestampOrder(
        string fieldName,
        bool useDifferentOffsets)
    {
        DateTimeOffset createdAt = CreatedAt;

        DateTimeOffset statusEffectiveFrom =
            StatusEffectiveFrom;

        DateTimeOffset updatedAt = UpdatedAt;

        if (fieldName == "statusEffectiveFrom")
        {
            statusEffectiveFrom = createdAt.AddTicks(-1);
        }
        else
        {
            updatedAt = statusEffectiveFrom.AddTicks(-1);
        }

        if (useDifferentOffsets)
        {
            createdAt = createdAt.ToOffset(
                TimeSpan.FromHours(-7));

            statusEffectiveFrom = statusEffectiveFrom.ToOffset(
                fieldName == "statusEffectiveFrom"
                    ? TimeSpan.FromHours(8)
                    : TimeSpan.FromHours(-5));

            updatedAt = updatedAt.ToOffset(
                TimeSpan.FromHours(8));
        }

        var exception = Assert.Throws<ArgumentException>(
            () => RestoreCustomer(
                createdAt: createdAt,
                statusEffectiveFrom: statusEffectiveFrom,
                updatedAt: updatedAt));

        Assert.Equal(fieldName, exception.ParamName);
    }

    [Fact]
    public void ReconstituteIndividual_DoesNotExposeInvalidPersonalName()
    {
        const string invalidName = " SYNTHETIC ";

        var exception = Assert.Throws<ArgumentException>(
            () => RestoreCustomer(firstName: invalidName));

        Assert.Equal("firstName", exception.ParamName);

        Assert.DoesNotContain(
            "SYNTHETIC",
            exception.Message);
    }
}
