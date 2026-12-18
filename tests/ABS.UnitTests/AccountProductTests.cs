using ABS.Domain.Constants;
using ABS.Domain.Entities;
using Xunit;

namespace ABS.UnitTests;

public class AccountProductTests
{
    private static readonly DateTimeOffset TestTimestamp =
        new(2026, 12, 10, 10, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(AccountTypeConstants.CheckingId)]
    [InlineData(AccountTypeConstants.SavingsId)]
    public void Create_WithSupportedAccountType_CreatesProduct(
        long accountTypeId)
    {
        var product = AccountProduct.Create(
            accountTypeId,
            "BASIC",
            "Basic account product",
            "USD",
            TestTimestamp);

        Assert.Equal(accountTypeId, product.AccountTypeId);
        Assert.Equal("BASIC", product.ProductCode);
        Assert.Equal("Basic account product", product.Description);
        Assert.Equal("USD", product.CurrencyCode);
    }

    [Fact]
    public void Create_NewProduct_HasUnassignedIdentifier()
    {
        var product = CreateValidProduct();

        Assert.Equal(0L, product.AccountProductId);
    }

    [Theory]
    [InlineData("basic-ck", "BASIC-CK")]
    [InlineData("  premium-ck  ", "PREMIUM-CK")]
    [InlineData("student_ck", "STUDENT_CK")]
    [InlineData("checking123", "CHECKING123")]
    public void Create_WithValidProductCode_NormalizesCode(
        string input,
        string expected)
    {
        var product = AccountProduct.Create(
            AccountTypeConstants.CheckingId,
            input,
            "Checking product",
            "USD",
            TestTimestamp);

        Assert.Equal(expected, product.ProductCode);
    }

    [Fact]
    public void Create_WithMaximumLengthProductCode_AcceptsCode()
    {
        string code = new('A', 20);

        var product = AccountProduct.Create(
            AccountTypeConstants.CheckingId,
            code,
            "Checking product",
            "USD",
            TestTimestamp);

        Assert.Equal(code, product.ProductCode);
        Assert.Equal(20, product.ProductCode.Length);
    }

    [Fact]
    public void Create_WithDescriptionWhitespace_TrimsDescription()
    {
        var product = AccountProduct.Create(
            AccountTypeConstants.CheckingId,
            "BASIC-CK",
            "  Basic checking product  ",
            "USD",
            TestTimestamp);

        Assert.Equal("Basic checking product", product.Description);
    }

    [Fact]
    public void Create_WithMaximumLengthDescription_AcceptsDescription()
    {
        string description = new('A', 255);

        var product = AccountProduct.Create(
            AccountTypeConstants.CheckingId,
            "BASIC-CK",
            description,
            "USD",
            TestTimestamp);

        Assert.Equal(description, product.Description);
    }

    [Fact]
    public void Create_WithoutConfigurationOverrides_PreservesNulls()
    {
        var product = CreateValidProduct();

        Assert.Null(product.MaxJointOwners);
        Assert.Null(product.MaxCoBorrowers);
        Assert.Null(product.DormancyEnabled);
        Assert.Null(product.DormancyThresholdDays);
        Assert.Null(product.AllowDormantDeposits);
        Assert.Null(product.RequireDormancyReactivation);
    }

    [Fact]
    public void Create_WithZeroOwnershipOverrides_PreservesZero()
    {
        var product = AccountProduct.Create(
            AccountTypeConstants.CheckingId,
            "BASIC-CK",
            "Basic checking product",
            "USD",
            TestTimestamp,
            maxJointOwners: 0,
            maxCoBorrowers: 0);

        Assert.Equal(0, product.MaxJointOwners);
        Assert.Equal(0, product.MaxCoBorrowers);
    }

    [Fact]
    public void Create_WithFalseBooleanOverrides_PreservesFalse()
    {
        var product = AccountProduct.Create(
            AccountTypeConstants.CheckingId,
            "BASIC-CK",
            "Basic checking product",
            "USD",
            TestTimestamp,
            dormancyEnabled: false,
            allowDormantDeposits: false,
            requireDormancyReactivation: false);

        Assert.Equal(false, product.DormancyEnabled);
        Assert.Equal(false, product.AllowDormantDeposits);
        Assert.Equal(false, product.RequireDormancyReactivation);
    }

    [Fact]
    public void Create_WithExplicitConfigurationOverrides_PreservesValues()
    {
        var product = AccountProduct.Create(
            AccountTypeConstants.SavingsId,
            "PREMIUM-SV",
            "Premium savings product",
            "USD",
            TestTimestamp,
            maxJointOwners: 5,
            maxCoBorrowers: 2,
            dormancyEnabled: true,
            dormancyThresholdDays: 180,
            allowDormantDeposits: true,
            requireDormancyReactivation: true);

        Assert.Equal(5, product.MaxJointOwners);
        Assert.Equal(2, product.MaxCoBorrowers);
        Assert.Equal(true, product.DormancyEnabled);
        Assert.Equal(180, product.DormancyThresholdDays);
        Assert.Equal(true, product.AllowDormantDeposits);
        Assert.Equal(true, product.RequireDormancyReactivation);
    }

    [Fact]
    public void Create_WithMinimumDormancyThreshold_AcceptsOneDay()
    {
        var product = AccountProduct.Create(
            AccountTypeConstants.CheckingId,
            "BASIC-CK",
            "Basic checking product",
            "USD",
            TestTimestamp,
            dormancyThresholdDays: 1);

        Assert.Equal(1, product.DormancyThresholdDays);
    }

    [Fact]
    public void Create_WithMonetaryRequirements_PreservesValues()
    {
        var product = AccountProduct.Create(
            AccountTypeConstants.SavingsId,
            "PREMIUM-SV",
            "Premium savings product",
            "USD",
            TestTimestamp,
            minimumOpeningDeposit: 100.50m,
            minimumBalance: 500.25m);

        Assert.Equal(100.50m, product.MinimumOpeningDeposit);
        Assert.Equal(500.25m, product.MinimumBalance);
    }

    [Fact]
    public void Create_WithDefaultPolicies_InitializesExpectedValues()
    {
        var product = CreateValidProduct();

        Assert.Equal(0.00m, product.MinimumOpeningDeposit);
        Assert.Equal(0.00m, product.MinimumBalance);
        Assert.False(product.AllowOverdraft);
        Assert.True(product.AllowIndividualCustomers);
        Assert.False(product.AllowOrganizationCustomers);
        Assert.True(product.IsAssignable);
    }

    [Fact]
    public void Create_WithNonAssignableProduct_PreservesAssignability()
    {
        var product = AccountProduct.Create(
            AccountTypeConstants.CheckingId,
            "LEGACY-CK",
            "Legacy checking product",
            "USD",
            TestTimestamp,
            isAssignable: false);

        Assert.False(product.IsAssignable);
    }

    [Fact]
    public void Create_WithIndividualEligibilityDisabled_PreservesValue()
    {
        var product = AccountProduct.Create(
            AccountTypeConstants.CheckingId,
            "INACTIVE-CK",
            "Inactive checking product",
            "USD",
            TestTimestamp,
            allowIndividualCustomers: false,
            isAssignable: false);

        Assert.False(product.AllowIndividualCustomers);
    }

    [Fact]
    public void Create_WithTimestamp_InitializesLifecycleDates()
    {
        var product = CreateValidProduct();

        Assert.Equal(TestTimestamp, product.EffectiveFrom);
        Assert.Equal(TestTimestamp, product.CreatedAt);
        Assert.Equal(TestTimestamp, product.UpdatedAt);
    }

    [Fact]
    public void Create_WithNonUtcTimestamp_NormalizesAllDatesToUtc()
    {
        var timestamp = new DateTimeOffset(
            2026, 12, 10, 18, 0, 0,
            TimeSpan.FromHours(8));

        var product = AccountProduct.Create(
            AccountTypeConstants.CheckingId,
            "BASIC-CK",
            "Basic checking product",
            "USD",
            timestamp);

        Assert.Equal(TestTimestamp, product.EffectiveFrom);
        Assert.Equal(TestTimestamp, product.CreatedAt);
        Assert.Equal(TestTimestamp, product.UpdatedAt);

        Assert.Equal(TimeSpan.Zero, product.EffectiveFrom.Offset);
        Assert.Equal(TimeSpan.Zero, product.CreatedAt.Offset);
        Assert.Equal(TimeSpan.Zero, product.UpdatedAt.Offset);
    }

    private static AccountProduct CreateValidProduct()
    {
        return AccountProduct.Create(
            AccountTypeConstants.CheckingId,
            "BASIC-CK",
            "Basic checking product",
            "USD",
            TestTimestamp);
    }
}


public sealed class AccountProductMonetaryTests
{
    private static readonly DateTimeOffset MonetaryTimestamp =
        new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static ABS.Domain.Entities.AccountProduct CreateProduct(
        decimal minimumOpeningDeposit = 0m,
        decimal minimumBalance = 0m,
        long accountTypeId =
            ABS.Domain.Constants.AccountTypeConstants.CheckingId)
    {
        return ABS.Domain.Entities.AccountProduct.Create(
            accountTypeId: accountTypeId,
            productCode: "MONETARY_TEST",
            description: "Monetary test product",
            currencyCode: "USD",
            timestamp: MonetaryTimestamp,
            minimumOpeningDeposit: minimumOpeningDeposit,
            minimumBalance: minimumBalance);
    }

    [Fact]
    public void Create_UsesCanonicalUsdCurrency()
    {
        var product = CreateProduct();

        Assert.Equal(
            ABS.Domain.Constants.CurrencyConstants.UsdId,
            product.CurrencyId);

        Assert.Equal("USD", product.CurrencyCode);
        Assert.Equal("840", product.Currency.CurrencyNumericCode);
        Assert.Equal(2, product.Currency.MinorUnitDigits);
        Assert.True(product.Currency.IsSupported);
        Assert.True(product.Currency.IsActive);
    }

    [Fact]
    public void Create_CurrencyProjectionsMatchDefinition()
    {
        var product = CreateProduct();

        Assert.Equal(
            product.Currency.CurrencyId,
            product.CurrencyId);

        Assert.Equal(
            product.Currency.CurrencyCode,
            product.CurrencyCode);
    }

    [Fact]
    public void Create_MinimumOpeningDepositUsesProductCurrency()
    {
        var product = CreateProduct(
            minimumOpeningDeposit: 100.25m);

        Assert.Same(
            product.Currency,
            product.MinimumOpeningDepositAmount.Currency);

        Assert.Equal(
            100.25m,
            product.MinimumOpeningDepositAmount.Amount);
    }

    [Fact]
    public void Create_MinimumBalanceUsesProductCurrency()
    {
        var product = CreateProduct(
            minimumBalance: 25.75m);

        Assert.Same(
            product.Currency,
            product.MinimumBalanceAmount.Currency);

        Assert.Equal(
            25.75m,
            product.MinimumBalanceAmount.Amount);
    }

    [Fact]
    public void Create_PrimitiveAmountsMatchMoneyProjections()
    {
        var product = CreateProduct(
            minimumOpeningDeposit: 125.50m,
            minimumBalance: 75.25m);

        Assert.Equal(
            product.MinimumOpeningDepositAmount.Amount,
            product.MinimumOpeningDeposit);

        Assert.Equal(
            product.MinimumBalanceAmount.Amount,
            product.MinimumBalance);
    }

    [Fact]
    public void Create_DefaultRequirementsAreCurrencyAwareZero()
    {
        var product = CreateProduct();

        var expected =
            ABS.Domain.ValueObjects.Money.Zero(
                product.Currency);

        Assert.Equal(
            expected,
            product.MinimumOpeningDepositAmount);

        Assert.Equal(
            expected,
            product.MinimumBalanceAmount);
    }

    public static TheoryData<decimal> ValidMonetaryRequirements =>
        new()
        {
            0m,
            0.00m,
            0.01m,
            1m,
            100.25m,
            100.2500m,
            2500.99m,
            999_999_999_999_999.99m
        };

    [Theory]
    [MemberData(nameof(ValidMonetaryRequirements))]
    public void Create_PreservesValidOpeningDeposit(decimal amount)
    {
        var product = CreateProduct(
            minimumOpeningDeposit: amount);

        Assert.Equal(amount, product.MinimumOpeningDeposit);
        Assert.Equal(
            amount,
            product.MinimumOpeningDepositAmount.Amount);
    }

    [Theory]
    [MemberData(nameof(ValidMonetaryRequirements))]
    public void Create_PreservesValidMinimumBalance(decimal amount)
    {
        var product = CreateProduct(
            minimumBalance: amount);

        Assert.Equal(amount, product.MinimumBalance);
        Assert.Equal(
            amount,
            product.MinimumBalanceAmount.Amount);
    }

    [Theory]
    [InlineData(ABS.Domain.Constants.AccountTypeConstants.CheckingId)]
    [InlineData(ABS.Domain.Constants.AccountTypeConstants.SavingsId)]
    public void Create_SupportedAccountTypesUseUsd(long accountTypeId)
    {
        var product = CreateProduct(
            minimumOpeningDeposit: 100.25m,
            minimumBalance: 50.50m,
            accountTypeId: accountTypeId);

        Assert.Equal(accountTypeId, product.AccountTypeId);
        Assert.Equal("USD", product.CurrencyCode);

        Assert.Equal(
            "USD",
            product.MinimumOpeningDepositAmount.CurrencyCode);

        Assert.Equal(
            "USD",
            product.MinimumBalanceAmount.CurrencyCode);
    }

    [Fact]
    public void Create_MonetaryRequirementsRemainIndependent()
    {
        var product = CreateProduct(
            minimumOpeningDeposit: 100m,
            minimumBalance: 25m);

        var additionalAmount =
            ABS.Domain.ValueObjects.Money.Create(
                50m,
                product.Currency);

        var calculatedAmount =
            product.MinimumOpeningDepositAmount.Add(
                additionalAmount);

        Assert.Equal(150m, calculatedAmount.Amount);
        Assert.Equal(100m, product.MinimumOpeningDeposit);
        Assert.Equal(25m, product.MinimumBalance);
    }

    [Theory]
    [InlineData("Currency")]
    [InlineData("CurrencyId")]
    [InlineData("CurrencyCode")]
    [InlineData("MinimumOpeningDepositAmount")]
    [InlineData("MinimumBalanceAmount")]
    [InlineData("MinimumOpeningDeposit")]
    [InlineData("MinimumBalance")]
    public void MonetaryProperties_AreReadOnly(string propertyName)
    {
        var property =
            typeof(ABS.Domain.Entities.AccountProduct)
                .GetProperty(propertyName);

        Assert.NotNull(property);
        Assert.False(property.CanWrite);
    }

    [Fact]
    public void MonetaryProperties_UseApprovedTypes()
    {
        Type productType =
            typeof(ABS.Domain.Entities.AccountProduct);

        Assert.Equal(
            typeof(ABS.Domain.Entities.Currency),
            productType.GetProperty("Currency")!.PropertyType);

        Assert.Equal(
            typeof(long),
            productType.GetProperty("CurrencyId")!.PropertyType);

        Assert.Equal(
            typeof(ABS.Domain.ValueObjects.Money),
            productType.GetProperty(
                "MinimumOpeningDepositAmount")!.PropertyType);

        Assert.Equal(
            typeof(ABS.Domain.ValueObjects.Money),
            productType.GetProperty(
                "MinimumBalanceAmount")!.PropertyType);
    }

    [Fact]
    public void MonetaryProperties_HaveNoIndependentPrimitiveStorage()
    {
        var fields =
            typeof(ABS.Domain.Entities.AccountProduct)
                .GetFields(
                    System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.NonPublic);

        Assert.DoesNotContain(
            fields,
            field => field.FieldType == typeof(decimal));

        Assert.DoesNotContain(
            fields,
            field => field.Name ==
                "<CurrencyCode>k__BackingField");

        Assert.DoesNotContain(
            fields,
            field => field.Name ==
                "<CurrencyId>k__BackingField");
    }

    [Fact]
    public void Create_CurrencyReferenceMetadataIsIndependentOfProductTimestamp()
    {
        var first = CreateProduct();

        var second =
            ABS.Domain.Entities.AccountProduct.Create(
                accountTypeId:
                    ABS.Domain.Constants.AccountTypeConstants.CheckingId,
                productCode: "SECOND_PRODUCT",
                description: "Second monetary test product",
                currencyCode: "USD",
                timestamp: MonetaryTimestamp.AddDays(30));

        Assert.NotEqual(first.CreatedAt, second.CreatedAt);

        Assert.Equal(
            first.Currency.CreatedAt,
            second.Currency.CreatedAt);

        Assert.True(
            first.Currency.HasSameDefinition(second.Currency));
    }
}
