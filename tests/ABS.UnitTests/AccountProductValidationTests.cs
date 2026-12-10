using ABS.Domain.Constants;
using ABS.Domain.Entities;
using Xunit;

namespace ABS.UnitTests;

public class AccountProductValidationTests
{
    private static readonly DateTimeOffset TestTimestamp =
        new(2026, 12, 10, 10, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(3L)]
    [InlineData(4L)]
    [InlineData(5L)]
    [InlineData(6L)]
    [InlineData(7L)]
    [InlineData(999L)]
    public void Create_WithUnsupportedAccountType_ThrowsException(
        long accountTypeId)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => AccountProduct.Create(
                accountTypeId,
                "BASIC-CK",
                "Basic checking product",
                "USD",
                TestTimestamp));

        Assert.Equal("accountTypeId", exception.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithMissingProductCode_ThrowsException(
        string? productCode)
    {
        var exception = Assert.ThrowsAny<ArgumentException>(
            () => AccountProduct.Create(
                AccountTypeConstants.CheckingId,
                productCode!,
                "Basic checking product",
                "USD",
                TestTimestamp));

        Assert.Equal("productCode", exception.ParamName);
    }

    [Fact]
    public void Create_WithExcessiveProductCodeLength_ThrowsException()
    {
        string productCode = new('A', 21);

        var exception = Assert.ThrowsAny<ArgumentException>(
            () => AccountProduct.Create(
                AccountTypeConstants.CheckingId,
                productCode,
                "Basic checking product",
                "USD",
                TestTimestamp));

        Assert.Equal("productCode", exception.ParamName);
    }

    [Theory]
    [InlineData("BASIC CK")]
    [InlineData("BASIC.CK")]
    [InlineData("BASIC/CK")]
    [InlineData("BASIC@CK")]
    [InlineData("BASIC\tCK")]
    [InlineData("BASIC\0CK")]
    [InlineData("BÁSIC-CK")]
    [InlineData("基本-CK")]
    public void Create_WithInvalidProductCodeCharacters_ThrowsException(
        string productCode)
    {
        var exception = Assert.ThrowsAny<ArgumentException>(
            () => AccountProduct.Create(
                AccountTypeConstants.CheckingId,
                productCode,
                "Basic checking product",
                "USD",
                TestTimestamp));

        Assert.Equal("productCode", exception.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithMissingDescription_ThrowsException(
        string? description)
    {
        var exception = Assert.ThrowsAny<ArgumentException>(
            () => AccountProduct.Create(
                AccountTypeConstants.CheckingId,
                "BASIC-CK",
                description!,
                "USD",
                TestTimestamp));

        Assert.Equal("description", exception.ParamName);
    }

    [Fact]
    public void Create_WithExcessiveDescriptionLength_ThrowsException()
    {
        string description = new('A', 256);

        var exception = Assert.ThrowsAny<ArgumentException>(
            () => AccountProduct.Create(
                AccountTypeConstants.CheckingId,
                "BASIC-CK",
                description,
                "USD",
                TestTimestamp));

        Assert.Equal("description", exception.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("EUR")]
    [InlineData("TWD")]
    [InlineData("JPY")]
    [InlineData("usd")]
    [InlineData(" USD ")]
    public void Create_WithUnsupportedCurrency_ThrowsException(
        string? currencyCode)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => AccountProduct.Create(
                AccountTypeConstants.CheckingId,
                "BASIC-CK",
                "Basic checking product",
                currencyCode!,
                TestTimestamp));

        Assert.Equal("currencyCode", exception.ParamName);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void Create_WithNegativeMaxJointOwners_ThrowsException(
        int maxJointOwners)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => AccountProduct.Create(
                AccountTypeConstants.CheckingId,
                "BASIC-CK",
                "Basic checking product",
                "USD",
                TestTimestamp,
                maxJointOwners: maxJointOwners));

        Assert.Equal("maxJointOwners", exception.ParamName);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void Create_WithNegativeMaxCoBorrowers_ThrowsException(
        int maxCoBorrowers)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => AccountProduct.Create(
                AccountTypeConstants.CheckingId,
                "BASIC-CK",
                "Basic checking product",
                "USD",
                TestTimestamp,
                maxCoBorrowers: maxCoBorrowers));

        Assert.Equal("maxCoBorrowers", exception.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void Create_WithInvalidDormancyThreshold_ThrowsException(
        int dormancyThresholdDays)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => AccountProduct.Create(
                AccountTypeConstants.CheckingId,
                "BASIC-CK",
                "Basic checking product",
                "USD",
                TestTimestamp,
                dormancyThresholdDays: dormancyThresholdDays));

        Assert.Equal("dormancyThresholdDays", exception.ParamName);
    }

    [Fact]
    public void Create_WithNegativeMinimumOpeningDeposit_ThrowsException()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => AccountProduct.Create(
                AccountTypeConstants.CheckingId,
                "BASIC-CK",
                "Basic checking product",
                "USD",
                TestTimestamp,
                minimumOpeningDeposit: -0.01m));

        Assert.Equal("minimumOpeningDeposit", exception.ParamName);
    }

    [Fact]
    public void Create_WithNegativeMinimumBalance_ThrowsException()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => AccountProduct.Create(
                AccountTypeConstants.CheckingId,
                "BASIC-CK",
                "Basic checking product",
                "USD",
                TestTimestamp,
                minimumBalance: -0.01m));

        Assert.Equal("minimumBalance", exception.ParamName);
    }

    [Fact]
    public void Create_WithOverdraftEnabled_ThrowsException()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => AccountProduct.Create(
                AccountTypeConstants.CheckingId,
                "BASIC-CK",
                "Basic checking product",
                "USD",
                TestTimestamp,
                allowOverdraft: true));

        Assert.Equal("allowOverdraft", exception.ParamName);
    }

    [Fact]
    public void Create_WithOrganizationEligibilityEnabled_ThrowsException()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => AccountProduct.Create(
                AccountTypeConstants.CheckingId,
                "BASIC-CK",
                "Basic checking product",
                "USD",
                TestTimestamp,
                allowOrganizationCustomers: true));

        Assert.Equal("allowOrganizationCustomers", exception.ParamName);
    }
}
