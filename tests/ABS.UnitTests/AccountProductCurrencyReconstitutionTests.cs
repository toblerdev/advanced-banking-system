using ABS.Domain.Entities;
using Xunit;

namespace ABS.UnitTests;

public sealed class AccountProductCurrencyReconstitutionTests
{
    private static readonly DateTimeOffset CreatedAt =
        new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset UpdatedAt =
        new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

    private static Currency Currency(
        bool supported = true,
        bool active = true,
        int minorUnits = 2)
    {
        return ABS.Domain.Entities.Currency.Reconstitute(
            1, "USD", "840", "US Dollar", minorUnits,
            supported, active, CreatedAt, UpdatedAt);
    }

    private static AccountProduct Restore(Currency currency, decimal openingDeposit = 25.00m)
    {
        return AccountProduct.Reconstitute(
            accountProductId: 101,
            accountTypeId: 1,
            productCode: "CHECKING",
            description: "Checking",
            currency: currency,
            effectiveFrom: CreatedAt,
            createdAt: CreatedAt,
            updatedAt: UpdatedAt,
            maxJointOwners: null,
            maxCoBorrowers: null,
            dormancyEnabled: null,
            dormancyThresholdDays: null,
            allowDormantDeposits: null,
            requireDormancyReactivation: null,
            minimumOpeningDeposit: openingDeposit,
            minimumBalance: 0.00m,
            allowOverdraft: false,
            allowIndividualCustomers: true,
            allowOrganizationCustomers: false,
            isAssignable: true);
    }

    [Fact]
    public void Reconstitute_PreservesAuthoritativeCurrencyInstance()
    {
        Currency currency = Currency();

        AccountProduct product = Restore(currency);

        Assert.Same(currency, product.Currency);
        Assert.Equal(101L, product.AccountProductId);
        Assert.Equal(25.00m, product.MinimumOpeningDeposit);
        Assert.Equal(UpdatedAt, product.UpdatedAt);
        Assert.Same(currency, product.MinimumOpeningDepositAmount.Currency);
        Assert.Same(currency, product.MinimumBalanceAmount.Currency);
    }

    [Fact]
    public void Reconstitute_UnsupportedCurrency_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => Restore(Currency(supported: false)));
    }

    [Fact]
    public void Reconstitute_InactiveCurrency_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => Restore(Currency(active: false)));
    }

    [Fact]
    public void Reconstitute_NullCurrency_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => Restore(null!));
    }

    [Fact]
    public void Reconstitute_CurrencyPrecisionViolation_Throws()
    {
        Currency currency = Currency(minorUnits: 0);

        Assert.Throws<ArgumentException>(
            () => Restore(currency, openingDeposit: 25.50m));
    }
}
