using ABS.Domain.Entities;
using ABS.Domain.Enums;
using ABS.Domain.Services;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public sealed class EffectiveProductConfigurationImpactEvaluatorTests
{
    public static IEnumerable<object[]> ChangeCombinations()
    {
        for (int mask = 0; mask < 64; mask++)
        {
            yield return new object[] { mask };
        }
    }

    [Theory]
    [MemberData(nameof(ChangeCombinations))]
    public void Compare_IdentifiesEveryCombinationOfChangedProperties(
        int mask)
    {
        EffectiveProductConfiguration current =
            CreateConfiguration();

        EffectiveProductConfiguration proposed =
            CreateConfiguration(
                maxJointOwners:
                    (mask & 1) != 0 ? 5 : 3,

                maxCoBorrowers:
                    (mask & 2) != 0 ? 4 : 2,

                dormancyEnabled:
                    (mask & 4) == 0,

                dormancyThresholdDays:
                    (mask & 8) != 0 ? 180 : 365,

                allowDormantDeposits:
                    (mask & 16) != 0,

                requireDormancyReactivation:
                    (mask & 32) == 0);

        EffectiveProductConfigurationChanges expected =
            (EffectiveProductConfigurationChanges)mask;

        EffectiveProductConfigurationChanges forward =
            EffectiveProductConfigurationImpactEvaluator.Compare(
                current,
                proposed);

        EffectiveProductConfigurationChanges reverse =
            EffectiveProductConfigurationImpactEvaluator.Compare(
                proposed,
                current);

        Assert.Equal(expected, forward);
        Assert.Equal(expected, reverse);
    }

    [Fact]
    public void Compare_RejectsNullCurrentConfiguration()
    {
        EffectiveProductConfiguration proposed =
            CreateConfiguration();

        var exception = Assert.Throws<ArgumentNullException>(
            () => EffectiveProductConfigurationImpactEvaluator.Compare(
                null!,
                proposed));

        Assert.Equal("current", exception.ParamName);
    }

    [Fact]
    public void Compare_RejectsNullProposedConfiguration()
    {
        EffectiveProductConfiguration current =
            CreateConfiguration();

        var exception = Assert.Throws<ArgumentNullException>(
            () => EffectiveProductConfigurationImpactEvaluator.Compare(
                current,
                null!));

        Assert.Equal("proposed", exception.ParamName);
    }

    [Fact]
    public void Compare_ReturnsNoneForSameConfigurationInstance()
    {
        EffectiveProductConfiguration configuration =
            CreateConfiguration();

        Assert.Equal(
            EffectiveProductConfigurationChanges.None,
            EffectiveProductConfigurationImpactEvaluator.Compare(
                configuration,
                configuration));
    }

    [Fact]
    public void Compare_ReturnsNoneWhenDifferentSourcesResolveToEqualValues()
    {
        AccountProduct inheritedProduct =
            ProductConfigurationTestData.CreateProduct();

        AccountProduct explicitProduct =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 2L,
                maxJointOwners: 3,
                maxCoBorrowers: 2,
                dormancyEnabled: true,
                dormancyThresholdDays: 365,
                allowDormantDeposits: false,
                requireDormancyReactivation: true);

        BankConfiguration originalBankConfiguration =
            ProductConfigurationTestData.CreateBankConfiguration();

        BankConfiguration differentBankConfiguration =
            ProductConfigurationTestData.CreateBankConfiguration(
                defaultMaxJointOwners: 7,
                defaultMaxCoBorrowers: 6,
                defaultDormancyEnabled: false,
                defaultDormancyThresholdDays: 180,
                defaultAllowDormantDeposits: true,
                defaultRequireDormancyReactivation: false);

        EffectiveProductConfiguration current =
            EffectiveProductConfigurationResolver.Resolve(
                inheritedProduct,
                originalBankConfiguration,
                ProductConfigurationTestData.Timestamp);

        EffectiveProductConfiguration proposed =
            EffectiveProductConfigurationResolver.Resolve(
                explicitProduct,
                differentBankConfiguration,
                ProductConfigurationTestData.Timestamp);

        Assert.NotSame(current, proposed);

        Assert.Equal(
            EffectiveProductConfigurationChanges.None,
            EffectiveProductConfigurationImpactEvaluator.Compare(
                current,
                proposed));
    }

    [Fact]
    public void Compare_IdentifiesChangesOnlyToInheritedSettings()
    {
        AccountProduct product =
            ProductConfigurationTestData.CreateProduct(
                maxJointOwners: 5,
                maxCoBorrowers: 0,
                dormancyEnabled: null,
                dormancyThresholdDays: 365,
                allowDormantDeposits: null,
                requireDormancyReactivation: true);

        BankConfiguration original =
            ProductConfigurationTestData.CreateBankConfiguration();

        DateTimeOffset laterTimestamp =
            ProductConfigurationTestData.Timestamp.AddDays(1);

        BankConfiguration revised =
            ProductConfigurationTestData.CreateBankConfiguration(
                defaultMaxJointOwners: 7,
                defaultMaxCoBorrowers: 6,
                defaultDormancyEnabled: false,
                defaultDormancyThresholdDays: 180,
                defaultAllowDormantDeposits: true,
                defaultRequireDormancyReactivation: false,
                effectiveFrom: laterTimestamp);

        EffectiveProductConfiguration current =
            EffectiveProductConfigurationResolver.Resolve(
                product,
                original,
                ProductConfigurationTestData.Timestamp);

        EffectiveProductConfiguration proposed =
            EffectiveProductConfigurationResolver.Resolve(
                product,
                revised,
                laterTimestamp);

        EffectiveProductConfigurationChanges expected =
            EffectiveProductConfigurationChanges.DormancyEnabled |
            EffectiveProductConfigurationChanges.AllowDormantDeposits;

        Assert.Equal(
            expected,
            EffectiveProductConfigurationImpactEvaluator.Compare(
                current,
                proposed));
    }

    [Fact]
    public void Compare_ReturnsNoneWhenExplicitOverridePreservesInheritedValue()
    {
        AccountProduct originalProduct =
            ProductConfigurationTestData.CreateProduct();

        BankConfiguration originalBankConfiguration =
            ProductConfigurationTestData.CreateBankConfiguration(
                defaultMaxJointOwners: 3);

        DateTimeOffset laterTimestamp =
            ProductConfigurationTestData.Timestamp.AddDays(1);

        AccountProduct preservedProduct =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: originalProduct.AccountProductId,
                maxJointOwners: 3,
                effectiveFrom: laterTimestamp);

        BankConfiguration revisedBankConfiguration =
            ProductConfigurationTestData.CreateBankConfiguration(
                defaultMaxJointOwners: 2,
                effectiveFrom: laterTimestamp);

        EffectiveProductConfiguration current =
            EffectiveProductConfigurationResolver.Resolve(
                originalProduct,
                originalBankConfiguration,
                ProductConfigurationTestData.Timestamp);

        EffectiveProductConfiguration proposed =
            EffectiveProductConfigurationResolver.Resolve(
                preservedProduct,
                revisedBankConfiguration,
                laterTimestamp);

        Assert.Null(originalProduct.MaxJointOwners);
        Assert.Equal(3, preservedProduct.MaxJointOwners);

        Assert.Equal(3, current.MaxJointOwners);
        Assert.Equal(3, proposed.MaxJointOwners);

        Assert.Equal(
            EffectiveProductConfigurationChanges.None,
            EffectiveProductConfigurationImpactEvaluator.Compare(
                current,
                proposed));
    }

    [Fact]
    public void Compare_DoesNotModifyEitherConfiguration()
    {
        EffectiveProductConfiguration current =
            CreateConfiguration();

        EffectiveProductConfiguration proposed =
            CreateConfiguration(
                maxJointOwners: 0,
                maxCoBorrowers: 0,
                dormancyEnabled: false,
                dormancyThresholdDays: 1,
                allowDormantDeposits: true,
                requireDormancyReactivation: false);

        EffectiveProductConfigurationChanges expected =
            EffectiveProductConfigurationChanges.MaxJointOwners |
            EffectiveProductConfigurationChanges.MaxCoBorrowers |
            EffectiveProductConfigurationChanges.DormancyEnabled |
            EffectiveProductConfigurationChanges.DormancyThresholdDays |
            EffectiveProductConfigurationChanges.AllowDormantDeposits |
            EffectiveProductConfigurationChanges.RequireDormancyReactivation;

        EffectiveProductConfigurationChanges result =
            EffectiveProductConfigurationImpactEvaluator.Compare(
                current,
                proposed);

        Assert.Equal(expected, result);

        Assert.Equal(3, current.MaxJointOwners);
        Assert.Equal(2, current.MaxCoBorrowers);
        Assert.True(current.DormancyEnabled);
        Assert.Equal(365, current.DormancyThresholdDays);
        Assert.False(current.AllowDormantDeposits);
        Assert.True(current.RequireDormancyReactivation);

        Assert.Equal(0, proposed.MaxJointOwners);
        Assert.Equal(0, proposed.MaxCoBorrowers);
        Assert.False(proposed.DormancyEnabled);
        Assert.Equal(1, proposed.DormancyThresholdDays);
        Assert.True(proposed.AllowDormantDeposits);
        Assert.False(proposed.RequireDormancyReactivation);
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
