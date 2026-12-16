using ABS.Domain.Entities;
using ABS.Domain.Services;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public sealed class EffectiveProductConfigurationResolverTests
{
    [Fact]
    public void Resolve_InheritsAllAuthoritativeBankDefaults()
    {
        AccountProduct product =
            ProductConfigurationTestData.CreateProduct();

        BankConfiguration bankConfiguration =
            ProductConfigurationTestData.CreateBankConfiguration(
                defaultMaxJointOwners: 7,
                defaultMaxCoBorrowers: 4,
                defaultDormancyEnabled: false,
                defaultDormancyThresholdDays: 90,
                defaultAllowDormantDeposits: true,
                defaultRequireDormancyReactivation: false);

        EffectiveProductConfiguration result =
            Resolve(product, bankConfiguration);

        AssertConfiguration(
            result, 7, 4, false, 90, true, false);
    }

    [Fact]
    public void Resolve_PrefersAllExplicitProductOverrides()
    {
        AccountProduct product =
            ProductConfigurationTestData.CreateProduct(
                maxJointOwners: 0,
                maxCoBorrowers: 6,
                dormancyEnabled: false,
                dormancyThresholdDays: 720,
                allowDormantDeposits: false,
                requireDormancyReactivation: true);

        BankConfiguration bankConfiguration =
            ProductConfigurationTestData.CreateBankConfiguration(
                defaultMaxJointOwners: 3,
                defaultMaxCoBorrowers: 2,
                defaultDormancyEnabled: true,
                defaultDormancyThresholdDays: 365,
                defaultAllowDormantDeposits: true,
                defaultRequireDormancyReactivation: false);

        EffectiveProductConfiguration result =
            Resolve(product, bankConfiguration);

        AssertConfiguration(
            result, 0, 6, false, 720, false, true);
    }

    [Fact]
    public void Resolve_SupportsMixedInheritanceAndOverrides()
    {
        AccountProduct product =
            ProductConfigurationTestData.CreateProduct(
                maxJointOwners: 5,
                maxCoBorrowers: null,
                dormancyEnabled: null,
                dormancyThresholdDays: 180,
                allowDormantDeposits: false,
                requireDormancyReactivation: null);

        BankConfiguration bankConfiguration =
            ProductConfigurationTestData.CreateBankConfiguration(
                defaultMaxJointOwners: 3,
                defaultMaxCoBorrowers: 2,
                defaultDormancyEnabled: true,
                defaultDormancyThresholdDays: 365,
                defaultAllowDormantDeposits: true,
                defaultRequireDormancyReactivation: true);

        EffectiveProductConfiguration result =
            Resolve(product, bankConfiguration);

        AssertConfiguration(
            result, 5, 2, true, 180, false, true);
    }

    [Theory]
    [InlineData(0, null, null, null, null, null,
        0, 2, true, 365, true, true)]
    [InlineData(null, 0, null, null, null, null,
        3, 0, true, 365, true, true)]
    [InlineData(null, null, false, null, null, null,
        3, 2, false, 365, true, true)]
    [InlineData(null, null, null, 90, null, null,
        3, 2, true, 90, true, true)]
    [InlineData(null, null, null, null, false, null,
        3, 2, true, 365, false, true)]
    [InlineData(null, null, null, null, null, false,
        3, 2, true, 365, true, false)]
    public void Resolve_EvaluatesEachPropertyIndependently(
        int? maxJointOwners,
        int? maxCoBorrowers,
        bool? dormancyEnabled,
        int? dormancyThresholdDays,
        bool? allowDormantDeposits,
        bool? requireDormancyReactivation,
        int expectedMaxJointOwners,
        int expectedMaxCoBorrowers,
        bool expectedDormancyEnabled,
        int expectedDormancyThresholdDays,
        bool expectedAllowDormantDeposits,
        bool expectedRequireDormancyReactivation)
    {
        AccountProduct product =
            ProductConfigurationTestData.CreateProduct(
                maxJointOwners: maxJointOwners,
                maxCoBorrowers: maxCoBorrowers,
                dormancyEnabled: dormancyEnabled,
                dormancyThresholdDays: dormancyThresholdDays,
                allowDormantDeposits: allowDormantDeposits,
                requireDormancyReactivation:
                    requireDormancyReactivation);

        BankConfiguration bankConfiguration =
            ProductConfigurationTestData.CreateBankConfiguration(
                defaultAllowDormantDeposits: true);

        EffectiveProductConfiguration result =
            Resolve(product, bankConfiguration);

        AssertConfiguration(
            result,
            expectedMaxJointOwners,
            expectedMaxCoBorrowers,
            expectedDormancyEnabled,
            expectedDormancyThresholdDays,
            expectedAllowDormantDeposits,
            expectedRequireDormancyReactivation);
    }

    [Fact]
    public void Resolve_UsesChangedBankDefaultsForInheritedValues()
    {
        AccountProduct product =
            ProductConfigurationTestData.CreateProduct();

        BankConfiguration original =
            ProductConfigurationTestData.CreateBankConfiguration(
                defaultMaxJointOwners: 3,
                defaultMaxCoBorrowers: 2,
                defaultDormancyEnabled: true,
                defaultDormancyThresholdDays: 365,
                defaultAllowDormantDeposits: false,
                defaultRequireDormancyReactivation: true);

        DateTimeOffset laterTimestamp =
            ProductConfigurationTestData.Timestamp.AddDays(1);

        BankConfiguration revised =
            ProductConfigurationTestData.CreateBankConfiguration(
                defaultMaxJointOwners: 5,
                defaultMaxCoBorrowers: 4,
                defaultDormancyEnabled: false,
                defaultDormancyThresholdDays: 180,
                defaultAllowDormantDeposits: true,
                defaultRequireDormancyReactivation: false,
                effectiveFrom: laterTimestamp);

        EffectiveProductConfiguration before =
            Resolve(product, original);

        EffectiveProductConfiguration after =
            EffectiveProductConfigurationResolver.Resolve(
                product,
                revised,
                laterTimestamp);

        AssertConfiguration(
            before, 3, 2, true, 365, false, true);

        AssertConfiguration(
            after, 5, 4, false, 180, true, false);

        Assert.NotEqual(before, after);
    }

    [Fact]
    public void Resolve_PreservesExplicitOverridesThatMatchPreviousDefaults()
    {
        AccountProduct product =
            ProductConfigurationTestData.CreateProduct(
                maxJointOwners: 3,
                maxCoBorrowers: 2,
                dormancyEnabled: true,
                dormancyThresholdDays: 365,
                allowDormantDeposits: false,
                requireDormancyReactivation: true);

        BankConfiguration original =
            ProductConfigurationTestData.CreateBankConfiguration();

        DateTimeOffset laterTimestamp =
            ProductConfigurationTestData.Timestamp.AddDays(1);

        BankConfiguration revised =
            ProductConfigurationTestData.CreateBankConfiguration(
                defaultMaxJointOwners: 1,
                defaultMaxCoBorrowers: 0,
                defaultDormancyEnabled: false,
                defaultDormancyThresholdDays: 180,
                defaultAllowDormantDeposits: true,
                defaultRequireDormancyReactivation: false,
                effectiveFrom: laterTimestamp);

        EffectiveProductConfiguration before =
            Resolve(product, original);

        EffectiveProductConfiguration after =
            EffectiveProductConfigurationResolver.Resolve(
                product,
                revised,
                laterTimestamp);

        AssertConfiguration(
            before, 3, 2, true, 365, false, true);

        AssertConfiguration(
            after, 3, 2, true, 365, false, true);

        Assert.Equal(before, after);
    }

    [Fact]
    public void Resolve_IsDeterministicAndDoesNotModifyInputs()
    {
        AccountProduct product =
            ProductConfigurationTestData.CreateProduct(
                maxJointOwners: 0,
                maxCoBorrowers: null,
                dormancyEnabled: false,
                dormancyThresholdDays: null,
                allowDormantDeposits: null,
                requireDormancyReactivation: true);

        BankConfiguration bankConfiguration =
            ProductConfigurationTestData.CreateBankConfiguration(
                defaultAllowDormantDeposits: true);

        DateTimeOffset productUpdatedAt =
            product.UpdatedAt;

        DateTimeOffset configurationUpdatedAt =
            bankConfiguration.UpdatedAt;

        EffectiveProductConfiguration first =
            Resolve(product, bankConfiguration);

        EffectiveProductConfiguration second =
            Resolve(product, bankConfiguration);

        Assert.NotSame(first, second);
        Assert.Equal(first, second);

        AssertConfiguration(
            first, 0, 2, false, 365, true, true);

        Assert.Equal(0, product.MaxJointOwners);
        Assert.Null(product.MaxCoBorrowers);
        Assert.Equal(false, product.DormancyEnabled);
        Assert.Null(product.DormancyThresholdDays);
        Assert.Null(product.AllowDormantDeposits);
        Assert.Equal(true, product.RequireDormancyReactivation);

        Assert.Equal(3, bankConfiguration.DefaultMaxJointOwners);
        Assert.Equal(2, bankConfiguration.DefaultMaxCoBorrowers);
        Assert.True(bankConfiguration.DefaultDormancyEnabled);
        Assert.Equal(
            365,
            bankConfiguration.DefaultDormancyThresholdDays);
        Assert.True(bankConfiguration.DefaultAllowDormantDeposits);
        Assert.True(
            bankConfiguration.DefaultRequireDormancyReactivation);

        Assert.Equal(productUpdatedAt, product.UpdatedAt);

        Assert.Equal(
            configurationUpdatedAt,
            bankConfiguration.UpdatedAt);
    }

    private static EffectiveProductConfiguration Resolve(
        AccountProduct product,
        BankConfiguration bankConfiguration)
    {
        return EffectiveProductConfigurationResolver.Resolve(
            product,
            bankConfiguration,
            ProductConfigurationTestData.Timestamp);
    }

    private static void AssertConfiguration(
        EffectiveProductConfiguration configuration,
        int maxJointOwners,
        int maxCoBorrowers,
        bool dormancyEnabled,
        int dormancyThresholdDays,
        bool allowDormantDeposits,
        bool requireDormancyReactivation)
    {
        Assert.Equal(
            maxJointOwners,
            configuration.MaxJointOwners);

        Assert.Equal(
            maxCoBorrowers,
            configuration.MaxCoBorrowers);

        Assert.Equal(
            dormancyEnabled,
            configuration.DormancyEnabled);

        Assert.Equal(
            dormancyThresholdDays,
            configuration.DormancyThresholdDays);

        Assert.Equal(
            allowDormantDeposits,
            configuration.AllowDormantDeposits);

        Assert.Equal(
            requireDormancyReactivation,
            configuration.RequireDormancyReactivation);
    }
}
