using ABS.Domain.Constants;
using ABS.Domain.Entities;
using Xunit;

namespace ABS.UnitTests;

public class CustomerReconstitutionUnicodeTests
{
    private const string SupplementaryCharacter = "\U00020BB7";

    private static readonly DateOnly CurrentDate =
        new(2026, 12, 8);

    private static readonly DateOnly DateOfBirth =
        new(1985, 6, 15);

    private static readonly DateTimeOffset Timestamp =
        new(2026, 12, 8, 8, 0, 0, TimeSpan.Zero);

    private static Customer RestoreCustomer(
        string customerNumber = "0012-AB_9",
        string firstName = "John",
        string? middleName = "Michael",
        string lastName = "Smith")
    {
        return Customer.ReconstituteIndividual(
            4201L,
            customerNumber,
            CustomerTypeConstants.IndividualId,
            CustomerStatusConstants.ActiveId,
            firstName,
            middleName,
            lastName,
            DateOfBirth,
            CurrentDate,
            Timestamp,
            Timestamp,
            Timestamp);
    }

    private static Customer RestoreWithFieldValue(
        string fieldName,
        string value)
    {
        return fieldName switch
        {
            "customerNumber" =>
                RestoreCustomer(customerNumber: value),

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

    private static string CreateUnicodeName(
        int scalarCount,
        bool useCombiningCharacters)
    {
        if (useCombiningCharacters)
        {
            string value = string.Concat(
                Enumerable.Repeat(
                    "e\u0301",
                    scalarCount / 2));

            return scalarCount % 2 == 0
                ? value
                : value + "e";
        }

        return string.Concat(
            Enumerable.Repeat(
                SupplementaryCharacter,
                scalarCount));
    }

    [Theory]
    [InlineData("Jos\u00E9", "Mar\u00EDa", "Garc\u00EDa")]
    [InlineData("美玲", "小美", "陳")]
    [InlineData("Jose\u0301", "Mari\u0301a", "Garci\u0301a")]
    [InlineData("\U00020BB7", null, "陳")]
    [InlineData("Jean-Pierre", "Mary Ann", "O'Connor")]
    [InlineData("\u00C9lodie", "mArIa", "Dvo\u0159\u00E1k")]
    public void ReconstituteIndividual_PreservesInternationalNames(
        string firstName,
        string? middleName,
        string lastName)
    {
        Customer customer = RestoreCustomer(
            firstName: firstName,
            middleName: middleName,
            lastName: lastName);

        Assert.Equal(
            firstName,
            customer.IndividualCustomer.FirstName);

        Assert.Equal(
            middleName,
            customer.IndividualCustomer.MiddleName);

        Assert.Equal(
            lastName,
            customer.IndividualCustomer.LastName);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReconstituteIndividual_AcceptsMaximumUnicodeNameLengths(
        bool useCombiningCharacters)
    {
        string value = CreateUnicodeName(
            100,
            useCombiningCharacters);

        Customer customer = RestoreCustomer(
            firstName: value,
            middleName: value,
            lastName: value);

        int expectedLength =
            useCombiningCharacters ? 100 : 200;

        Assert.Equal(expectedLength, value.Length);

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
    [InlineData("firstName", false)]
    [InlineData("middleName", false)]
    [InlineData("lastName", false)]
    [InlineData("firstName", true)]
    [InlineData("middleName", true)]
    [InlineData("lastName", true)]
    public void ReconstituteIndividual_RejectsOversizedUnicodeName(
        string fieldName,
        bool useCombiningCharacters)
    {
        string value = CreateUnicodeName(
            101,
            useCombiningCharacters);

        var exception = Assert.Throws<ArgumentException>(
            () => RestoreWithFieldValue(
                fieldName,
                value));

        Assert.Equal(fieldName, exception.ParamName);
    }

    [Theory]
    [InlineData("customerNumber", 0x0000)]
    [InlineData("firstName", 0x0000)]
    [InlineData("middleName", 0x0000)]
    [InlineData("lastName", 0x0000)]
    [InlineData("customerNumber", 0xD800)]
    [InlineData("firstName", 0xD800)]
    [InlineData("middleName", 0xD800)]
    [InlineData("lastName", 0xD800)]
    [InlineData("customerNumber", 0xDC00)]
    [InlineData("firstName", 0xDC00)]
    [InlineData("middleName", 0xDC00)]
    [InlineData("lastName", 0xDC00)]
    public void ReconstituteIndividual_RejectsInvalidUnicodeCodeUnit(
        string fieldName,
        int codeUnit)
    {
        string value = "ABC" + (char)codeUnit + "DEF";

        var exception = Assert.Throws<ArgumentException>(
            () => RestoreWithFieldValue(
                fieldName,
                value));

        Assert.Equal(fieldName, exception.ParamName);
    }

    [Theory]
    [InlineData("firstName", "\u00A0John")]
    [InlineData("firstName", "John\u3000")]
    [InlineData("firstName", "\u00A0")]
    [InlineData("middleName", "\u00A0Michael")]
    [InlineData("middleName", "Michael\u3000")]
    [InlineData("middleName", "\u00A0")]
    [InlineData("lastName", "\u00A0Smith")]
    [InlineData("lastName", "Smith\u3000")]
    [InlineData("lastName", "\u00A0")]
    public void ReconstituteIndividual_RejectsNoncanonicalUnicodeWhitespace(
        string fieldName,
        string value)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => RestoreWithFieldValue(
                fieldName,
                value));

        Assert.Equal(fieldName, exception.ParamName);
    }

    [Theory]
    [InlineData("\u00C4B-001")]
    [InlineData("\u5168-01")]
    [InlineData("\uFF21B-01")]
    [InlineData("\u0661\u0662")]
    [InlineData("A\u212A-01")]
    [InlineData("\u0131B-01")]
    [InlineData("\U00020BB7")]
    [InlineData("E\u0301-01")]
    public void ReconstituteIndividual_RejectsNonAsciiCustomerNumber(
        string customerNumber)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => RestoreCustomer(
                customerNumber: customerNumber));

        Assert.Equal("customerNumber", exception.ParamName);
    }
}
