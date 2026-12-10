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
