
using ABS.Domain.Entities;
using Xunit;

namespace ABS.UnitTests;

public class CustomerUnicodeValidationTests
{
    private const string SupplementaryCharacter = "\U00020BB7";

    private static readonly DateOnly CurrentDate =
        new(2026, 12, 8);

    private static readonly DateOnly DateOfBirth =
        new(1985, 6, 15);

    private static readonly DateTimeOffset Timestamp =
        new(2026, 12, 8, 8, 0, 0, TimeSpan.Zero);

    private static string CreateUnicodeString(int length)
    {
        return string.Concat(
            Enumerable.Repeat(
                SupplementaryCharacter,
                length));
    }

    private static Customer CreateCustomer(
        string customerNumber = "C0001001",
        string firstName = "John",
        string? middleName = "Michael",
        string lastName = "Smith")
    {
        return Customer.CreateIndividual(
            customerNumber,
            firstName,
            middleName,
            lastName,
            DateOfBirth,
            CurrentDate,
            Timestamp);
    }

    private static Customer CreateWithFieldValue(
        string fieldName,
        string value)
    {
        return fieldName switch
        {
            "customerNumber" =>
                CreateCustomer(customerNumber: value),

            "firstName" =>
                CreateCustomer(firstName: value),

            "middleName" =>
                CreateCustomer(middleName: value),

            "lastName" =>
                CreateCustomer(lastName: value),

            _ => throw new ArgumentOutOfRangeException(
                nameof(fieldName))
        };
    }

    [Theory]
    [InlineData(1)]
    [InlineData(10)]
    [InlineData(20)]
    [InlineData(21)]
    public void CustomerNumber_RejectsSupplementaryUnicodeCharacters(
        int characterCount)
    {
        string value = CreateUnicodeString(characterCount);

        var exception = Assert.Throws<ArgumentException>(
            () => CreateCustomer(customerNumber: value));

        Assert.Equal("customerNumber", exception.ParamName);
    }

    [Theory]
    [InlineData("\u00C4B-123")]
    [InlineData("\u5168123")]
    [InlineData("\uFF21B-123")]
    [InlineData("\u0661\u0662\u0663")]
    [InlineData("A\u212A-01")]
    [InlineData("\u0131B-01")]
    public void CustomerNumber_RejectsNonAsciiBmpCharacters(
        string customerNumber)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => CreateCustomer(
                customerNumber: customerNumber));

        Assert.Equal("customerNumber", exception.ParamName);
    }

    [Fact]
    public void IndividualCustomer_AcceptsMaximumUnicodeNameLengths()
    {
        string value = CreateUnicodeString(100);

        Customer customer = CreateCustomer(
            firstName: value,
            middleName: value,
            lastName: value);

        Assert.Equal(200, value.Length);

        Assert.Equal(
            value,
            customer.IndividualCustomer.FirstName);

        Assert.Equal(
            value,
            customer.IndividualCustomer.MiddleName);

        Assert.Equal(
            value,
            customer.IndividualCustomer.LastName);
    }

    [Theory]
    [InlineData("firstName")]
    [InlineData("middleName")]
    [InlineData("lastName")]
    public void IndividualCustomer_RejectsOversizedUnicodeName(
        string fieldName)
    {
        string value = CreateUnicodeString(101);

        var exception = Assert.Throws<ArgumentException>(
            () => CreateWithFieldValue(fieldName, value));

        Assert.Equal(fieldName, exception.ParamName);
    }

    [Theory]
    [InlineData("customerNumber")]
    [InlineData("firstName")]
    [InlineData("middleName")]
    [InlineData("lastName")]
    public void Customer_RejectsEmbeddedNullCharacter(
        string fieldName)
    {
        const string value = "ABC\0DEF";

        var exception = Assert.Throws<ArgumentException>(
            () => CreateWithFieldValue(fieldName, value));

        Assert.Equal(fieldName, exception.ParamName);
    }

    [Theory]
    [InlineData("customerNumber")]
    [InlineData("firstName")]
    [InlineData("middleName")]
    [InlineData("lastName")]
    public void Customer_RejectsMalformedUnicode(
        string fieldName)
    {
        string value = "ABC" + (char)0xD800;

        var exception = Assert.Throws<ArgumentException>(
            () => CreateWithFieldValue(fieldName, value));

        Assert.Equal(fieldName, exception.ParamName);
    }
}
