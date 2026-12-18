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


public sealed class AccountProductMonetaryValidationTests
{
    private static readonly DateTimeOffset MonetaryTimestamp =
        new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static ABS.Domain.Entities.AccountProduct CreateProduct(
        decimal minimumOpeningDeposit = 0m,
        decimal minimumBalance = 0m,
        string currencyCode = "USD")
    {
        return ABS.Domain.Entities.AccountProduct.Create(
            accountTypeId:
                ABS.Domain.Constants.AccountTypeConstants.CheckingId,
            productCode: "VALIDATION_TEST",
            description: "Monetary validation product",
            currencyCode: currencyCode,
            timestamp: MonetaryTimestamp,
            minimumOpeningDeposit: minimumOpeningDeposit,
            minimumBalance: minimumBalance);
    }

    public static TheoryData<decimal> InvalidPrecisionAmounts =>
        new()
        {
            0.001m,
            0.009m,
            0.0001m,
            0.00001m,
            1.005m,
            100.251m,
            100.255m,
            100.9999m,
            999_999_999_999_999.991m,
            999_999_999_999_999.9999m
        };

    [Theory]
    [MemberData(nameof(InvalidPrecisionAmounts))]
    public void Create_RejectsOpeningDepositPrecision(decimal amount)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => CreateProduct(
                minimumOpeningDeposit: amount));

        Assert.Equal(
            "minimumOpeningDeposit",
            exception.ParamName);
    }

    [Theory]
    [MemberData(nameof(InvalidPrecisionAmounts))]
    public void Create_RejectsMinimumBalancePrecision(decimal amount)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => CreateProduct(
                minimumBalance: amount));

        Assert.Equal(
            "minimumBalance",
            exception.ParamName);
    }

    public static TheoryData<decimal> ExcessiveAmounts =>
        new()
        {
            1_000_000_000_000_000m,
            1_000_000_000_000_000.01m,
            10_000_000_000_000_000m,
            decimal.MaxValue
        };

    [Theory]
    [MemberData(nameof(ExcessiveAmounts))]
    public void Create_RejectsOpeningDepositCapacity(decimal amount)
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => CreateProduct(
                    minimumOpeningDeposit: amount));

        Assert.Equal(
            "minimumOpeningDeposit",
            exception.ParamName);
    }

    [Theory]
    [MemberData(nameof(ExcessiveAmounts))]
    public void Create_RejectsMinimumBalanceCapacity(decimal amount)
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => CreateProduct(
                    minimumBalance: amount));

        Assert.Equal(
            "minimumBalance",
            exception.ParamName);
    }

    public static TheoryData<decimal> NegativeAmounts =>
        new()
        {
            -0.001m,
            -0.01m,
            -1m,
            -999_999_999_999_999.99m,
            decimal.MinValue
        };

    [Theory]
    [MemberData(nameof(NegativeAmounts))]
    public void Create_RejectsNegativeOpeningDeposit(decimal amount)
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => CreateProduct(
                    minimumOpeningDeposit: amount));

        Assert.Equal(
            "minimumOpeningDeposit",
            exception.ParamName);
    }

    [Theory]
    [MemberData(nameof(NegativeAmounts))]
    public void Create_RejectsNegativeMinimumBalance(decimal amount)
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => CreateProduct(
                    minimumBalance: amount));

        Assert.Equal(
            "minimumBalance",
            exception.ParamName);
    }

    [Theory]
    [InlineData("EUR")]
    [InlineData("JPY")]
    [InlineData("KWD")]
    public void Create_RejectsRecognizedButUnsupportedCurrency(
        string currencyCode)
    {
        var currency =
            ABS.Domain.Entities.Currency.Resolve(
                currencyCode,
                MonetaryTimestamp);

        Assert.False(currency.IsSupported);

        var exception = Assert.Throws<ArgumentException>(
            () => CreateProduct(
                currencyCode: currencyCode));

        Assert.Equal("currencyCode", exception.ParamName);
    }

    [Fact]
    public void Create_InvalidCurrencyPrecedesMonetaryValidation()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => CreateProduct(
                minimumOpeningDeposit: 100.251m,
                minimumBalance: 50.251m,
                currencyCode: "EUR"));

        Assert.Equal("currencyCode", exception.ParamName);
    }

    [Fact]
    public void Create_OpeningDepositPrecisionPrecedesBalancePrecision()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => CreateProduct(
                minimumOpeningDeposit: 100.251m,
                minimumBalance: 50.251m));

        Assert.Equal(
            "minimumOpeningDeposit",
            exception.ParamName);
    }

    [Fact]
    public void Create_OpeningDepositCapacityPrecedesBalanceCapacity()
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => CreateProduct(
                    minimumOpeningDeposit: decimal.MaxValue,
                    minimumBalance: decimal.MaxValue));

        Assert.Equal(
            "minimumOpeningDeposit",
            exception.ParamName);
    }
}
