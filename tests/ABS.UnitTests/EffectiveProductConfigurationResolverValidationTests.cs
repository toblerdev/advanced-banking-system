using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.Services;
using ABS.Domain.ValueObjects;
using Xunit;

namespace ABS.UnitTests;

public sealed class EffectiveProductConfigurationResolverValidationTests
{
    [Fact]
    public void Resolve_RejectsNullProduct()
    {
        BankConfiguration bankConfiguration =
            ProductConfigurationTestData.CreateBankConfiguration();

        var exception = Assert.Throws<ArgumentNullException>(
            () => EffectiveProductConfigurationResolver.Resolve(
                null!,
                bankConfiguration,
                ProductConfigurationTestData.Timestamp));

        Assert.Equal("product", exception.ParamName);
    }

    [Fact]
    public void Resolve_RejectsNullBankConfiguration()
    {
        AccountProduct product =
            ProductConfigurationTestData.CreateProduct();

        var exception = Assert.Throws<ArgumentNullException>(
            () => EffectiveProductConfigurationResolver.Resolve(
                product,
                null!,
                ProductConfigurationTestData.Timestamp));

        Assert.Equal("bankConfiguration", exception.ParamName);
    }

    [Fact]
    public void Resolve_RejectsUnassignedProduct()
    {
        AccountProduct product =
            AccountProduct.Create(
                accountTypeId: AccountTypeConstants.CheckingId,
                productCode: "UNASSIGNED",
                description: "Synthetic unassigned product",
                currencyCode: "USD",
                timestamp: ProductConfigurationTestData.Timestamp);

        BankConfiguration bankConfiguration =
            ProductConfigurationTestData.CreateBankConfiguration();

        Assert.Equal(0L, product.AccountProductId);

        var exception = Assert.Throws<ArgumentException>(
            () => EffectiveProductConfigurationResolver.Resolve(
                product,
                bankConfiguration,
                ProductConfigurationTestData.Timestamp));

        Assert.Equal("product", exception.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(8)]
    [InlineData(14)]
    public void Resolve_RejectsMinimumEvaluationInstant(
        int offsetHours)
    {
        AccountProduct product =
            ProductConfigurationTestData.CreateProduct();

        BankConfiguration bankConfiguration =
            ProductConfigurationTestData.CreateBankConfiguration();

        DateTimeOffset invalidTimestamp =
            DateTimeOffset.MinValue.ToOffset(
                TimeSpan.FromHours(offsetHours));

        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => EffectiveProductConfigurationResolver.Resolve(
                product,
                bankConfiguration,
                invalidTimestamp));

        Assert.Equal("effectiveAt", exception.ParamName);
    }

    [Fact]
    public void Resolve_RejectsMinimumProductEffectiveTimestamp()
    {
        AccountProduct product =
            ProductConfigurationTestData.CreateProduct(
                effectiveFrom: DateTimeOffset.MinValue);

        BankConfiguration bankConfiguration =
            ProductConfigurationTestData.CreateBankConfiguration();

        var exception = Assert.Throws<ArgumentException>(
            () => EffectiveProductConfigurationResolver.Resolve(
                product,
                bankConfiguration,
                ProductConfigurationTestData.Timestamp));

        Assert.Equal("product", exception.ParamName);
    }

    [Fact]
    public void Resolve_RejectsProductNotYetEffective()
    {
        DateTimeOffset evaluationTimestamp =
            ProductConfigurationTestData.Timestamp;

        AccountProduct product =
            ProductConfigurationTestData.CreateProduct(
                effectiveFrom: evaluationTimestamp.AddTicks(1));

        BankConfiguration bankConfiguration =
            ProductConfigurationTestData.CreateBankConfiguration();

        var exception = Assert.Throws<ArgumentException>(
            () => EffectiveProductConfigurationResolver.Resolve(
                product,
                bankConfiguration,
                evaluationTimestamp));

        Assert.Equal("product", exception.ParamName);
    }

    [Fact]
    public void Resolve_RejectsBankConfigurationNotYetEffective()
    {
        DateTimeOffset evaluationTimestamp =
            ProductConfigurationTestData.Timestamp;

        AccountProduct product =
            ProductConfigurationTestData.CreateProduct();

        BankConfiguration bankConfiguration =
            ProductConfigurationTestData.CreateBankConfiguration(
                effectiveFrom: evaluationTimestamp.AddTicks(1));

        var exception = Assert.Throws<ArgumentException>(
            () => EffectiveProductConfigurationResolver.Resolve(
                product,
                bankConfiguration,
                evaluationTimestamp));

        Assert.Equal("bankConfiguration", exception.ParamName);
    }

    [Theory]
    [InlineData(-8)]
    [InlineData(0)]
    [InlineData(8)]
    public void Resolve_AcceptsEffectiveStartAcrossEquivalentOffsets(
        int offsetHours)
    {
        AccountProduct product =
            ProductConfigurationTestData.CreateProduct();

        BankConfiguration bankConfiguration =
            ProductConfigurationTestData.CreateBankConfiguration();

        DateTimeOffset evaluationTimestamp =
            ProductConfigurationTestData.Timestamp.ToOffset(
                TimeSpan.FromHours(offsetHours));

        EffectiveProductConfiguration result =
            EffectiveProductConfigurationResolver.Resolve(
                product,
                bankConfiguration,
                evaluationTimestamp);

        Assert.Equal(3, result.MaxJointOwners);
        Assert.Equal(2, result.MaxCoBorrowers);
        Assert.Equal(365, result.DormancyThresholdDays);
    }

    [Fact]
    public void Resolve_AcceptsNonassignableExistingProduct()
    {
        AccountProduct product =
            ProductConfigurationTestData.CreateProduct(
                isAssignable: false,
                maxJointOwners: 5);

        BankConfiguration bankConfiguration =
            ProductConfigurationTestData.CreateBankConfiguration();

        EffectiveProductConfiguration result =
            EffectiveProductConfigurationResolver.Resolve(
                product,
                bankConfiguration,
                ProductConfigurationTestData.Timestamp);

        Assert.False(product.IsAssignable);
        Assert.Equal(5, result.MaxJointOwners);
    }

    [Fact]
    public void Resolve_DoesNotEnforceIndividualCustomerEligibility()
    {
        AccountProduct product =
            ProductConfigurationTestData.CreateProduct(
                allowIndividualCustomers: false);

        BankConfiguration bankConfiguration =
            ProductConfigurationTestData.CreateBankConfiguration();

        EffectiveProductConfiguration result =
            EffectiveProductConfigurationResolver.Resolve(
                product,
                bankConfiguration,
                ProductConfigurationTestData.Timestamp);

        Assert.False(product.AllowIndividualCustomers);
        Assert.Equal(3, result.MaxJointOwners);
    }

    [Theory]
    [InlineData(2000)]
    [InlineData(2100)]
    public void Resolve_UsesSuppliedEvaluationTimestamp(
        int year)
    {
        DateTimeOffset effectiveTimestamp =
            new(year, 1, 1, 12, 0, 0, TimeSpan.Zero);

        AccountProduct product =
            ProductConfigurationTestData.CreateProduct(
                effectiveFrom: effectiveTimestamp);

        BankConfiguration bankConfiguration =
            ProductConfigurationTestData.CreateBankConfiguration(
                effectiveFrom: effectiveTimestamp);

        EffectiveProductConfiguration result =
            EffectiveProductConfigurationResolver.Resolve(
                product,
                bankConfiguration,
                effectiveTimestamp.AddDays(1));

        Assert.Equal(3, result.MaxJointOwners);
        Assert.Equal(365, result.DormancyThresholdDays);
    }

    [Theory]
    [InlineData(-1L)]
    [InlineData(0L)]
    [InlineData(2L)]
    public void BankConfiguration_PreventsInvalidIdentityFromReachingResolver(
        long bankConfigurationId)
    {
        DateTimeOffset timestamp =
            ProductConfigurationTestData.Timestamp;

        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => BankConfiguration.Reconstitute(
                bankConfigurationId: bankConfigurationId,
                defaultMaxJointOwners: 3,
                defaultMaxCoBorrowers: 2,
                defaultDormancyEnabled: true,
                defaultDormancyThresholdDays: 365,
                defaultAllowDormantDeposits: false,
                defaultRequireDormancyReactivation: true,
                effectiveFrom: timestamp,
                createdAt: timestamp,
                updatedAt: timestamp,
                baseCurrency: Currency.CreateUsd(timestamp),
                enabledCurrencies: new[] { Currency.CreateUsd(timestamp) }));

        Assert.Equal(
            "bankConfigurationId",
            exception.ParamName);
    }

    [Fact]
    public void BankConfiguration_PreventsMinimumEffectiveTimestampFromReachingResolver()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => ProductConfigurationTestData.CreateBankConfiguration(
                effectiveFrom: DateTimeOffset.MinValue));

        Assert.Equal("effectiveFrom", exception.ParamName);
    }
}
