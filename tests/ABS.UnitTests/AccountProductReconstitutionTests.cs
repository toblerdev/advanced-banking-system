using ABS.Domain.Constants;
using ABS.Domain.Entities;

namespace ABS.UnitTests;

public class AccountProductReconstitutionTests
{
    private static readonly DateTimeOffset CreatedAt =
        new(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset EffectiveFrom =
        CreatedAt.AddDays(1);

    private static readonly DateTimeOffset UpdatedAt =
        CreatedAt.AddDays(2);

    private static AccountProduct RestoreProduct(
        long accountProductId = 101L,
        long accountTypeId = AccountTypeConstants.CheckingId,
        string productCode = "BASIC_CHECKING",
        string currencyCode = "USD",
        DateTimeOffset? effectiveFrom = null,
        DateTimeOffset? createdAt = null,
        DateTimeOffset? updatedAt = null,
        int? maxJointOwners = null,
        int? maxCoBorrowers = null,
        bool? dormancyEnabled = null,
        int? dormancyThresholdDays = null,
        bool? allowDormantDeposits = null,
        bool? requireDormancyReactivation = null,
        decimal minimumOpeningDeposit = 0.00m,
        decimal minimumBalance = 0.00m,
        bool allowOverdraft = false,
        bool allowIndividualCustomers = true,
        bool allowOrganizationCustomers = false,
        bool isAssignable = true)
    {
        return AccountProduct.Reconstitute(
            accountProductId: accountProductId,
            accountTypeId: accountTypeId,
            productCode: productCode,
            description: "Basic Checking",
            currencyCode: currencyCode,
            effectiveFrom: effectiveFrom ?? EffectiveFrom,
            createdAt: createdAt ?? CreatedAt,
            updatedAt: updatedAt ?? UpdatedAt,
            maxJointOwners: maxJointOwners,
            maxCoBorrowers: maxCoBorrowers,
            dormancyEnabled: dormancyEnabled,
            dormancyThresholdDays: dormancyThresholdDays,
            allowDormantDeposits: allowDormantDeposits,
            requireDormancyReactivation:
                requireDormancyReactivation,
            minimumOpeningDeposit: minimumOpeningDeposit,
            minimumBalance: minimumBalance,
            allowOverdraft: allowOverdraft,
            allowIndividualCustomers: allowIndividualCustomers,
            allowOrganizationCustomers: allowOrganizationCustomers,
            isAssignable: isAssignable);
    }

    [Theory]
    [InlineData(1L)]
    [InlineData(101L)]
    [InlineData(2147483648L)]
    [InlineData(long.MaxValue)]
    public void Reconstitute_ValidId_RestoresIdentity(
        long accountProductId)
    {
        var product = RestoreProduct(
            accountProductId: accountProductId);

        Assert.Equal(
            accountProductId,
            product.AccountProductId);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(long.MinValue)]
    public void Reconstitute_InvalidId_ThrowsException(
        long accountProductId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => RestoreProduct(
                accountProductId: accountProductId));
    }

    [Fact]
    public void Reconstitute_RestoresClassification()
    {
        var product = RestoreProduct();

        Assert.Equal(
            AccountTypeConstants.CheckingId,
            product.AccountTypeId);

        Assert.Equal("BASIC_CHECKING", product.ProductCode);
        Assert.Equal("Basic Checking", product.Description);
        Assert.Equal("USD", product.CurrencyCode);
    }

    [Fact]
    public void Reconstitute_RestoresIndependentTimestamps()
    {
        var product = RestoreProduct();

        Assert.Equal(CreatedAt, product.CreatedAt);
        Assert.Equal(EffectiveFrom, product.EffectiveFrom);
        Assert.Equal(UpdatedAt, product.UpdatedAt);
    }

    [Fact]
    public void Reconstitute_NormalizesTimestampsToUtc()
    {
        var offset = TimeSpan.FromHours(8);

        var product = RestoreProduct(
            createdAt: CreatedAt.ToOffset(offset),
            effectiveFrom: EffectiveFrom.ToOffset(offset),
            updatedAt: UpdatedAt.ToOffset(offset));

        Assert.Equal(CreatedAt, product.CreatedAt);
        Assert.Equal(EffectiveFrom, product.EffectiveFrom);
        Assert.Equal(UpdatedAt, product.UpdatedAt);

        Assert.Equal(TimeSpan.Zero, product.CreatedAt.Offset);
        Assert.Equal(TimeSpan.Zero, product.EffectiveFrom.Offset);
        Assert.Equal(TimeSpan.Zero, product.UpdatedAt.Offset);
    }

    [Fact]
    public void Reconstitute_UpdatedBeforeCreated_ThrowsException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => RestoreProduct(
                updatedAt: CreatedAt.AddSeconds(-1)));
    }

    [Fact]
    public void Reconstitute_EffectiveBeforeCreated_ThrowsException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => RestoreProduct(
                effectiveFrom: CreatedAt.AddSeconds(-1)));
    }

    [Fact]
    public void Reconstitute_NonassignableProduct_IsAccepted()
    {
        var product = RestoreProduct(isAssignable: false);

        Assert.False(product.IsAssignable);
    }

    [Fact]
    public void Reconstitute_NullPolicyOverrides_PreservesNulls()
    {
        var product = RestoreProduct();

        Assert.Null(product.MaxJointOwners);
        Assert.Null(product.MaxCoBorrowers);
        Assert.Null(product.DormancyEnabled);
        Assert.Null(product.DormancyThresholdDays);
        Assert.Null(product.AllowDormantDeposits);
        Assert.Null(product.RequireDormancyReactivation);
    }

    [Fact]
    public void Reconstitute_ExplicitPolicies_PreservesValues()
    {
        var product = RestoreProduct(
            maxJointOwners: 2,
            maxCoBorrowers: 0,
            dormancyEnabled: true,
            dormancyThresholdDays: 180,
            allowDormantDeposits: false,
            requireDormancyReactivation: true,
            minimumOpeningDeposit: 100.00m,
            minimumBalance: 25.00m,
            allowIndividualCustomers: false,
            isAssignable: false);

        Assert.Equal(2, product.MaxJointOwners);
        Assert.Equal(0, product.MaxCoBorrowers);
        Assert.Equal(true, product.DormancyEnabled);
        Assert.Equal(180, product.DormancyThresholdDays);
        Assert.Equal(false, product.AllowDormantDeposits);
        Assert.Equal(true, product.RequireDormancyReactivation);
        Assert.Equal(100.00m, product.MinimumOpeningDeposit);
        Assert.Equal(25.00m, product.MinimumBalance);
        Assert.False(product.AllowOverdraft);
        Assert.False(product.AllowIndividualCustomers);
        Assert.False(product.AllowOrganizationCustomers);
        Assert.False(product.IsAssignable);
    }

    [Fact]
    public void Reconstitute_InvalidAccountType_ThrowsException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => RestoreProduct(accountTypeId: 999L));
    }

    [Fact]
    public void Reconstitute_InvalidProductCode_ThrowsException()
    {
        Assert.Throws<ArgumentException>(
            () => RestoreProduct(productCode: "INVALID CODE"));
    }

    [Fact]
    public void Reconstitute_UnsupportedCurrency_ThrowsException()
    {
        Assert.Throws<ArgumentException>(
            () => RestoreProduct(currencyCode: "EUR"));
    }

    [Fact]
    public void Reconstitute_NegativeMinimumBalance_ThrowsException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => RestoreProduct(minimumBalance: -1.00m));
    }

    [Fact]
    public void Reconstitute_OverdraftEnabled_ThrowsException()
    {
        Assert.Throws<ArgumentException>(
            () => RestoreProduct(allowOverdraft: true));
    }

    [Fact]
    public void Reconstitute_OrganizationsEnabled_ThrowsException()
    {
        Assert.Throws<ArgumentException>(
            () => RestoreProduct(
                allowOrganizationCustomers: true));
    }
}


public sealed class AccountProductMonetaryReconstitutionTests
{
    private static readonly DateTimeOffset CreatedAt =
        new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset EffectiveFrom =
        CreatedAt.AddDays(1);

    private static readonly DateTimeOffset UpdatedAt =
        CreatedAt.AddDays(2);

    private static ABS.Domain.Entities.AccountProduct RestoreProduct(
        decimal minimumOpeningDeposit = 0m,
        decimal minimumBalance = 0m,
        string currencyCode = "USD")
    {
        return ABS.Domain.Entities.AccountProduct.Reconstitute(
            accountProductId: 101L,
            accountTypeId:
                ABS.Domain.Constants.AccountTypeConstants.CheckingId,
            productCode: "RESTORED_PRODUCT",
            description: "Restored monetary product",
            currencyCode: currencyCode,
            effectiveFrom: EffectiveFrom,
            createdAt: CreatedAt,
            updatedAt: UpdatedAt,
            maxJointOwners: null,
            maxCoBorrowers: null,
            dormancyEnabled: null,
            dormancyThresholdDays: null,
            allowDormantDeposits: null,
            requireDormancyReactivation: null,
            minimumOpeningDeposit: minimumOpeningDeposit,
            minimumBalance: minimumBalance,
            allowOverdraft: false,
            allowIndividualCustomers: true,
            allowOrganizationCustomers: false,
            isAssignable: true);
    }

    [Fact]
    public void Reconstitute_RestoresCanonicalCurrency()
    {
        var product = RestoreProduct();

        Assert.Equal(
            ABS.Domain.Constants.CurrencyConstants.UsdId,
            product.CurrencyId);

        Assert.Equal("USD", product.CurrencyCode);
        Assert.Equal(2, product.Currency.MinorUnitDigits);
    }

    [Fact]
    public void Reconstitute_RestoresMonetaryRequirements()
    {
        var product = RestoreProduct(
            minimumOpeningDeposit: 125.75m,
            minimumBalance: 50.25m);

        Assert.Equal(
            125.75m,
            product.MinimumOpeningDepositAmount.Amount);

        Assert.Equal(
            50.25m,
            product.MinimumBalanceAmount.Amount);

        Assert.Same(
            product.Currency,
            product.MinimumOpeningDepositAmount.Currency);

        Assert.Same(
            product.Currency,
            product.MinimumBalanceAmount.Currency);
    }

    [Fact]
    public void Reconstitute_PreservesIdentityAndLifecycleMetadata()
    {
        var product = RestoreProduct(
            minimumOpeningDeposit: 100.25m,
            minimumBalance: 50.25m);

        Assert.Equal(101L, product.AccountProductId);
        Assert.Equal(CreatedAt, product.CreatedAt);
        Assert.Equal(EffectiveFrom, product.EffectiveFrom);
        Assert.Equal(UpdatedAt, product.UpdatedAt);
    }

    [Fact]
    public void Reconstitute_PreservesConfigurationInheritance()
    {
        var product = RestoreProduct();

        Assert.Null(product.MaxJointOwners);
        Assert.Null(product.MaxCoBorrowers);
        Assert.Null(product.DormancyEnabled);
        Assert.Null(product.DormancyThresholdDays);
        Assert.Null(product.AllowDormantDeposits);
        Assert.Null(product.RequireDormancyReactivation);
    }

    [Fact]
    public void Reconstitute_RestoresCurrencyAwareZero()
    {
        var product = RestoreProduct();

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

    public static TheoryData<decimal> ValidPersistedAmounts =>
        new()
        {
            0m,
            0.01m,
            100.25m,
            100.2500m,
            999_999_999_999_999.99m
        };

    [Theory]
    [MemberData(nameof(ValidPersistedAmounts))]
    public void Reconstitute_PreservesExactMonetaryValues(
        decimal amount)
    {
        var product = RestoreProduct(
            minimumOpeningDeposit: amount,
            minimumBalance: amount);

        Assert.Equal(amount, product.MinimumOpeningDeposit);
        Assert.Equal(amount, product.MinimumBalance);

        Assert.Equal(
            amount,
            product.MinimumOpeningDepositAmount.Amount);

        Assert.Equal(
            amount,
            product.MinimumBalanceAmount.Amount);
    }

    public static TheoryData<decimal> InvalidPersistedPrecision =>
        new()
        {
            0.001m,
            100.251m,
            100.255m,
            999_999_999_999_999.9999m
        };

    [Theory]
    [MemberData(nameof(InvalidPersistedPrecision))]
    public void Reconstitute_RejectsOpeningDepositPrecision(
        decimal amount)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => RestoreProduct(
                minimumOpeningDeposit: amount));

        Assert.Equal(
            "minimumOpeningDeposit",
            exception.ParamName);
    }

    [Theory]
    [MemberData(nameof(InvalidPersistedPrecision))]
    public void Reconstitute_RejectsMinimumBalancePrecision(
        decimal amount)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => RestoreProduct(
                minimumBalance: amount));

        Assert.Equal(
            "minimumBalance",
            exception.ParamName);
    }

    public static TheoryData<decimal> InvalidPersistedCapacity =>
        new()
        {
            1_000_000_000_000_000m,
            decimal.MaxValue
        };

    [Theory]
    [MemberData(nameof(InvalidPersistedCapacity))]
    public void Reconstitute_RejectsOpeningDepositCapacity(
        decimal amount)
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => RestoreProduct(
                    minimumOpeningDeposit: amount));

        Assert.Equal(
            "minimumOpeningDeposit",
            exception.ParamName);
    }

    [Theory]
    [MemberData(nameof(InvalidPersistedCapacity))]
    public void Reconstitute_RejectsMinimumBalanceCapacity(
        decimal amount)
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => RestoreProduct(
                    minimumBalance: amount));

        Assert.Equal(
            "minimumBalance",
            exception.ParamName);
    }

    [Theory]
    [InlineData("EUR")]
    [InlineData("JPY")]
    [InlineData("KWD")]
    public void Reconstitute_RejectsUnsupportedCurrency(
        string currencyCode)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => RestoreProduct(
                currencyCode: currencyCode));

        Assert.Equal("currencyCode", exception.ParamName);
    }

    [Fact]
    public void Reconstitute_RejectsNegativeOpeningDeposit()
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => RestoreProduct(
                    minimumOpeningDeposit: -0.01m));

        Assert.Equal(
            "minimumOpeningDeposit",
            exception.ParamName);
    }

    [Fact]
    public void Reconstitute_RejectsNegativeMinimumBalance()
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => RestoreProduct(
                    minimumBalance: -0.01m));

        Assert.Equal(
            "minimumBalance",
            exception.ParamName);
    }

    [Fact]
    public void Reconstitute_EquivalentRequirementsHaveValueEquality()
    {
        var first = RestoreProduct(
            minimumOpeningDeposit: 100.25m,
            minimumBalance: 50.50m);

        var second = RestoreProduct(
            minimumOpeningDeposit: 100.2500m,
            minimumBalance: 50.5000m);

        Assert.NotSame(first, second);

        Assert.Equal(
            first.MinimumOpeningDepositAmount,
            second.MinimumOpeningDepositAmount);

        Assert.Equal(
            first.MinimumBalanceAmount,
            second.MinimumBalanceAmount);
    }
}
