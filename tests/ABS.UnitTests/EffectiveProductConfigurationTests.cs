using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.Services;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public sealed class EffectiveProductConfigurationTests
{
    [Fact]
    public void Configuration_ExposesAllSixResolvedValues()
    {
        EffectiveProductConfiguration configuration =
            CreateConfiguration();

        Assert.Equal(3, configuration.MaxJointOwners);
        Assert.Equal(2, configuration.MaxCoBorrowers);
        Assert.True(configuration.DormancyEnabled);
        Assert.Equal(365, configuration.DormancyThresholdDays);
        Assert.False(configuration.AllowDormantDeposits);
        Assert.True(configuration.RequireDormancyReactivation);
    }

    [Fact]
    public void Configuration_UsesValueBasedEquality()
    {
        EffectiveProductConfiguration first =
            CreateConfiguration();

        EffectiveProductConfiguration second =
            CreateConfiguration();

        Assert.NotSame(first, second);
        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Fact]
    public void Configuration_EqualityDoesNotDependOnSource()
    {
        EffectiveProductConfiguration inherited =
            CreateConfiguration();

        AccountProduct explicitProduct =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 2L,
                maxJointOwners: 3,
                maxCoBorrowers: 2,
                dormancyEnabled: true,
                dormancyThresholdDays: 365,
                allowDormantDeposits: false,
                requireDormancyReactivation: true);

        BankConfiguration differentBankConfiguration =
            ProductConfigurationTestData.CreateBankConfiguration(
                defaultMaxJointOwners: 5,
                defaultMaxCoBorrowers: 4,
                defaultDormancyEnabled: false,
                defaultDormancyThresholdDays: 180,
                defaultAllowDormantDeposits: true,
                defaultRequireDormancyReactivation: false);

        EffectiveProductConfiguration explicitlyConfigured =
            EffectiveProductConfigurationResolver.Resolve(
                explicitProduct,
                differentBankConfiguration,
                ProductConfigurationTestData.Timestamp);

        Assert.NotSame(inherited, explicitlyConfigured);
        Assert.Equal(inherited, explicitlyConfigured);
        Assert.Equal(
            inherited.GetHashCode(),
            explicitlyConfigured.GetHashCode());
    }

    [Theory]
    [InlineData(4, 2, true, 365, false, true)]
    [InlineData(3, 4, true, 365, false, true)]
    [InlineData(3, 2, false, 365, false, true)]
    [InlineData(3, 2, true, 180, false, true)]
    [InlineData(3, 2, true, 365, true, true)]
    [InlineData(3, 2, true, 365, false, false)]
    public void Configuration_IsUnequalWhenAnyPropertyDiffers(
        int maxJointOwners,
        int maxCoBorrowers,
        bool dormancyEnabled,
        int dormancyThresholdDays,
        bool allowDormantDeposits,
        bool requireDormancyReactivation)
    {
        EffectiveProductConfiguration baseline =
            CreateConfiguration();

        EffectiveProductConfiguration changed =
            CreateConfiguration(
                maxJointOwners,
                maxCoBorrowers,
                dormancyEnabled,
                dormancyThresholdDays,
                allowDormantDeposits,
                requireDormancyReactivation);

        Assert.NotEqual(baseline, changed);
    }

    [Theory]
    [InlineData(0, 0, 1)]
    [InlineData(int.MaxValue, int.MaxValue, int.MaxValue)]
    public void Configuration_PreservesValidNumericBoundaries(
        int maxJointOwners,
        int maxCoBorrowers,
        int dormancyThresholdDays)
    {
        EffectiveProductConfiguration configuration =
            CreateConfiguration(
                maxJointOwners: maxJointOwners,
                maxCoBorrowers: maxCoBorrowers,
                dormancyThresholdDays: dormancyThresholdDays);

        Assert.Equal(
            maxJointOwners,
            configuration.MaxJointOwners);

        Assert.Equal(
            maxCoBorrowers,
            configuration.MaxCoBorrowers);

        Assert.Equal(
            dormancyThresholdDays,
            configuration.DormancyThresholdDays);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, false, true)]
    [InlineData(false, true, false)]
    [InlineData(false, true, true)]
    [InlineData(true, false, false)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    [InlineData(true, true, true)]
    public void Configuration_PreservesIndependentBooleanSettings(
        bool dormancyEnabled,
        bool allowDormantDeposits,
        bool requireDormancyReactivation)
    {
        EffectiveProductConfiguration configuration =
            CreateConfiguration(
                dormancyEnabled: dormancyEnabled,
                allowDormantDeposits: allowDormantDeposits,
                requireDormancyReactivation:
                    requireDormancyReactivation);

        Assert.Equal(
            dormancyEnabled,
            configuration.DormancyEnabled);

        Assert.Equal(
            allowDormantDeposits,
            configuration.AllowDormantDeposits);

        Assert.Equal(
            requireDormancyReactivation,
            configuration.RequireDormancyReactivation);

        Assert.Equal(365, configuration.DormancyThresholdDays);
    }

    private static EffectiveProductConfiguration CreateConfiguration(
        int maxJointOwners = 3,
        int maxCoBorrowers = 2,
        bool dormancyEnabled = true,
        int dormancyThresholdDays = 365,
        bool allowDormantDeposits = false,
        bool requireDormancyReactivation = true)
    {
        AccountProduct product =
            ProductConfigurationTestData.CreateProduct();

        BankConfiguration bankConfiguration =
            ProductConfigurationTestData.CreateBankConfiguration(
                maxJointOwners,
                maxCoBorrowers,
                dormancyEnabled,
                dormancyThresholdDays,
                allowDormantDeposits,
                requireDormancyReactivation);

        return EffectiveProductConfigurationResolver.Resolve(
            product,
            bankConfiguration,
            ProductConfigurationTestData.Timestamp);
    }
}

internal static class ProductConfigurationTestData
{
    internal static readonly DateTimeOffset Timestamp =
        new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    internal static AccountProduct CreateProduct(
        long accountProductId = 1L,
        long accountTypeId = AccountTypeConstants.CheckingId,
        int? maxJointOwners = null,
        int? maxCoBorrowers = null,
        bool? dormancyEnabled = null,
        int? dormancyThresholdDays = null,
        bool? allowDormantDeposits = null,
        bool? requireDormancyReactivation = null,
        decimal minimumOpeningDeposit = 0.00m,
        decimal minimumBalance = 0.00m,
        bool allowIndividualCustomers = true,
        bool isAssignable = true,
        DateTimeOffset? effectiveFrom = null)
    {
        DateTimeOffset effectiveTimestamp =
            effectiveFrom ?? Timestamp;

        return AccountProduct.Reconstitute(
            accountProductId: accountProductId,
            accountTypeId: accountTypeId,
            productCode: $"TEST-{accountProductId}",
            description: "Synthetic test product",
            currencyCode: "USD",
            effectiveFrom: effectiveTimestamp,
            createdAt: effectiveTimestamp,
            updatedAt: effectiveTimestamp,
            maxJointOwners: maxJointOwners,
            maxCoBorrowers: maxCoBorrowers,
            dormancyEnabled: dormancyEnabled,
            dormancyThresholdDays: dormancyThresholdDays,
            allowDormantDeposits: allowDormantDeposits,
            requireDormancyReactivation:
                requireDormancyReactivation,
            minimumOpeningDeposit: minimumOpeningDeposit,
            minimumBalance: minimumBalance,
            allowOverdraft: false,
            allowIndividualCustomers: allowIndividualCustomers,
            allowOrganizationCustomers: false,
            isAssignable: isAssignable);
    }

    internal static BankConfiguration CreateBankConfiguration(
        int defaultMaxJointOwners = 3,
        int defaultMaxCoBorrowers = 2,
        bool defaultDormancyEnabled = true,
        int defaultDormancyThresholdDays = 365,
        bool defaultAllowDormantDeposits = false,
        bool defaultRequireDormancyReactivation = true,
        DateTimeOffset? effectiveFrom = null)
    {
        DateTimeOffset effectiveTimestamp =
            effectiveFrom ?? Timestamp;

        return BankConfiguration.Reconstitute(
            bankConfigurationId:
                BankConfigurationConstants.SingletonId,
            defaultMaxJointOwners: defaultMaxJointOwners,
            defaultMaxCoBorrowers: defaultMaxCoBorrowers,
            defaultDormancyEnabled: defaultDormancyEnabled,
            defaultDormancyThresholdDays:
                defaultDormancyThresholdDays,
            defaultAllowDormantDeposits:
                defaultAllowDormantDeposits,
            defaultRequireDormancyReactivation:
                defaultRequireDormancyReactivation,
            effectiveFrom: effectiveTimestamp,
            createdAt: effectiveTimestamp,
            updatedAt: effectiveTimestamp,
            baseCurrency: Currency.CreateUsd(Timestamp),
            enabledCurrencies: new[] { Currency.CreateUsd(Timestamp) });
    }
}
