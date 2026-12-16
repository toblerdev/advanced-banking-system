using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.Enums;
using ABS.Domain.Services;
using Xunit;

namespace ABS.UnitTests;

public sealed class ProductReassignmentCompatibilityEvaluatorValidationTests
{
    [Fact]
    public void Evaluate_RejectsNullAccount()
    {
        AccountProduct destination =
            CreateDestinationProduct();

        var exception = Assert.Throws<ArgumentNullException>(
            () => ProductReassignmentCompatibilityEvaluator.Evaluate(
                null!,
                destination,
                ProductReassignmentTestData.EvaluationTimestamp));

        Assert.Equal("account", exception.ParamName);
    }

    [Fact]
    public void Evaluate_RejectsNullDestinationProduct()
    {
        BankAccount account =
            ProductReassignmentTestData.CreateAccount();

        var exception = Assert.Throws<ArgumentNullException>(
            () => ProductReassignmentCompatibilityEvaluator.Evaluate(
                account,
                null!,
                ProductReassignmentTestData.EvaluationTimestamp));

        Assert.Equal("destinationProduct", exception.ParamName);
    }

    [Fact]
    public void Evaluate_RejectsUnassignedAccount()
    {
        AccountProduct product =
            ProductConfigurationTestData.CreateProduct();

        BankAccount account =
            BankAccount.Create(
                accountNumber: "100000002",
                product: product,
                timestamp: ProductConfigurationTestData.Timestamp);

        Assert.Equal(0L, account.AccountId);

        var exception = Assert.Throws<ArgumentException>(
            () => ProductReassignmentCompatibilityEvaluator.Evaluate(
                account,
                CreateDestinationProduct(),
                ProductReassignmentTestData.EvaluationTimestamp));

        Assert.Equal("account", exception.ParamName);
    }

    [Fact]
    public void Evaluate_RejectsUnassignedDestinationProduct()
    {
        BankAccount account =
            ProductReassignmentTestData.CreateAccount();

        AccountProduct destination =
            CreateUnassignedProduct();

        Assert.Equal(0L, destination.AccountProductId);

        var exception = Assert.Throws<ArgumentException>(
            () => ProductReassignmentCompatibilityEvaluator.Evaluate(
                account,
                destination,
                ProductReassignmentTestData.EvaluationTimestamp));

        Assert.Equal("destinationProduct", exception.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(8)]
    [InlineData(14)]
    public void Evaluate_RejectsMinimumEvaluationInstant(
        int offsetHours)
    {
        BankAccount account =
            ProductReassignmentTestData.CreateAccount();

        DateTimeOffset invalidTimestamp =
            DateTimeOffset.MinValue.ToOffset(
                TimeSpan.FromHours(offsetHours));

        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => ProductReassignmentCompatibilityEvaluator.Evaluate(
                account,
                CreateDestinationProduct(),
                invalidTimestamp));

        Assert.Equal("effectiveAt", exception.ParamName);
    }

    [Fact]
    public void Evaluate_RejectsMinimumCurrentProductEffectiveTimestamp()
    {
        AccountProduct currentProduct =
            ProductConfigurationTestData.CreateProduct(
                effectiveFrom: DateTimeOffset.MinValue);

        BankAccount account =
            ProductReassignmentTestData.CreateAccount(
                product: currentProduct);

        var exception = Assert.Throws<ArgumentException>(
            () => ProductReassignmentCompatibilityEvaluator.Evaluate(
                account,
                CreateDestinationProduct(),
                ProductReassignmentTestData.EvaluationTimestamp));

        Assert.Equal("account", exception.ParamName);
    }

    [Fact]
    public void Evaluate_RejectsMinimumDestinationEffectiveTimestamp()
    {
        BankAccount account =
            ProductReassignmentTestData.CreateAccount();

        AccountProduct destination =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 2L,
                effectiveFrom: DateTimeOffset.MinValue);

        var exception = Assert.Throws<ArgumentException>(
            () => ProductReassignmentCompatibilityEvaluator.Evaluate(
                account,
                destination,
                ProductReassignmentTestData.EvaluationTimestamp));

        Assert.Equal("destinationProduct", exception.ParamName);
    }

    [Fact]
    public void BankAccount_PreventsUnassignedCurrentProduct()
    {
        AccountProduct unassignedProduct =
            CreateUnassignedProduct();

        var exception = Assert.Throws<ArgumentException>(
            () => ProductReassignmentTestData.CreateAccount(
                product: unassignedProduct));

        Assert.Equal("product", exception.ParamName);
    }

    [Theory]
    [InlineData(-1,
        ProductReassignmentCompatibilityResult
            .EffectiveAtNotAfterCurrentAssignment)]
    [InlineData(0,
        ProductReassignmentCompatibilityResult
            .EffectiveAtNotAfterCurrentAssignment)]
    [InlineData(1,
        ProductReassignmentCompatibilityResult.Compatible)]
    public void Evaluate_RequiresTimestampStrictlyAfterCurrentAssignment(
        int tickDifference,
        ProductReassignmentCompatibilityResult expectedResult)
    {
        DateTimeOffset assignmentTimestamp =
            ProductConfigurationTestData.Timestamp.AddDays(1);

        BankAccount account =
            ProductReassignmentTestData.CreateAccount(
                productEffectiveFrom: assignmentTimestamp,
                updatedAt: assignmentTimestamp);

        DateTimeOffset effectiveAt =
            assignmentTimestamp.AddTicks(tickDifference);

        Assert.Equal(
            expectedResult,
            ProductReassignmentCompatibilityEvaluator.Evaluate(
                account,
                CreateDestinationProduct(),
                effectiveAt));
    }

    [Theory]
    [InlineData(-1,
        ProductReassignmentCompatibilityResult
            .EffectiveAtBeforeAccountUpdatedAt)]
    [InlineData(0,
        ProductReassignmentCompatibilityResult.Compatible)]
    [InlineData(1,
        ProductReassignmentCompatibilityResult.Compatible)]
    public void Evaluate_RequiresTimestampAtOrAfterAccountUpdatedAt(
        int tickDifference,
        ProductReassignmentCompatibilityResult expectedResult)
    {
        DateTimeOffset updatedAt =
            ProductConfigurationTestData.Timestamp.AddDays(1);

        BankAccount account =
            ProductReassignmentTestData.CreateAccount(
                updatedAt: updatedAt);

        DateTimeOffset effectiveAt =
            updatedAt.AddTicks(tickDifference);

        Assert.Equal(
            expectedResult,
            ProductReassignmentCompatibilityEvaluator.Evaluate(
                account,
                CreateDestinationProduct(),
                effectiveAt));
    }

    [Theory]
    [InlineData(-8)]
    [InlineData(0)]
    [InlineData(8)]
    public void Evaluate_AcceptsProductEffectiveStartsAcrossEquivalentOffsets(
        int offsetHours)
    {
        DateTimeOffset effectiveTimestamp =
            ProductReassignmentTestData.EvaluationTimestamp;

        AccountProduct currentProduct =
            ProductConfigurationTestData.CreateProduct(
                effectiveFrom: effectiveTimestamp);

        AccountProduct destination =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 2L,
                effectiveFrom: effectiveTimestamp);

        BankAccount account =
            ProductReassignmentTestData.CreateAccount(
                product: currentProduct);

        DateTimeOffset effectiveAt =
            effectiveTimestamp.ToOffset(
                TimeSpan.FromHours(offsetHours));

        Assert.Equal(
            ProductReassignmentCompatibilityResult.Compatible,
            ProductReassignmentCompatibilityEvaluator.Evaluate(
                account,
                destination,
                effectiveAt));
    }

    [Theory]
    [InlineData(
        ProductReassignmentCompatibilityResult.SameProduct)]
    [InlineData(
        ProductReassignmentCompatibilityResult.AccountNotOpen)]
    [InlineData(
        ProductReassignmentCompatibilityResult
            .DestinationNotAssignable)]
    [InlineData(
        ProductReassignmentCompatibilityResult
            .CurrentProductNotEffective)]
    [InlineData(
        ProductReassignmentCompatibilityResult
            .DestinationProductNotEffective)]
    [InlineData(
        ProductReassignmentCompatibilityResult.AccountTypeMismatch)]
    [InlineData(
        ProductReassignmentCompatibilityResult
            .IndividualCustomersNotAllowed)]
    [InlineData(
        ProductReassignmentCompatibilityResult
            .InsufficientMinimumBalance)]
    [InlineData(
        ProductReassignmentCompatibilityResult
            .EffectiveAtNotAfterCurrentAssignment)]
    public void Evaluate_ReturnsFirstFailureWhenMultipleRulesFail(
        ProductReassignmentCompatibilityResult expectedResult)
    {
        DateTimeOffset normalEvaluationTimestamp =
            ProductReassignmentTestData.EvaluationTimestamp;

        DateTimeOffset futureTimestamp =
            normalEvaluationTimestamp.AddDays(1);

        bool sameProduct =
            expectedResult ==
                ProductReassignmentCompatibilityResult.SameProduct;

        bool accountNotOpen =
            expectedResult is
                ProductReassignmentCompatibilityResult.SameProduct or
                ProductReassignmentCompatibilityResult.AccountNotOpen;

        bool destinationNotAssignable =
            expectedResult is
                ProductReassignmentCompatibilityResult.AccountNotOpen or
                ProductReassignmentCompatibilityResult
                    .DestinationNotAssignable;

        bool currentProductNotEffective =
            expectedResult is
                ProductReassignmentCompatibilityResult
                    .DestinationNotAssignable or
                ProductReassignmentCompatibilityResult
                    .CurrentProductNotEffective;

        bool destinationProductNotEffective =
            expectedResult is
                ProductReassignmentCompatibilityResult
                    .CurrentProductNotEffective or
                ProductReassignmentCompatibilityResult
                    .DestinationProductNotEffective;

        bool accountTypeMismatch =
            expectedResult is
                ProductReassignmentCompatibilityResult
                    .DestinationProductNotEffective or
                ProductReassignmentCompatibilityResult
                    .AccountTypeMismatch;

        bool individualsNotAllowed =
            expectedResult is
                ProductReassignmentCompatibilityResult
                    .AccountTypeMismatch or
                ProductReassignmentCompatibilityResult
                    .IndividualCustomersNotAllowed;

        bool insufficientBalance =
            expectedResult is
                ProductReassignmentCompatibilityResult
                    .IndividualCustomersNotAllowed or
                ProductReassignmentCompatibilityResult
                    .InsufficientMinimumBalance;

        bool invalidAssignmentTimestamp =
            expectedResult is
                ProductReassignmentCompatibilityResult
                    .InsufficientMinimumBalance or
                ProductReassignmentCompatibilityResult
                    .EffectiveAtNotAfterCurrentAssignment;

        AccountProduct currentProduct =
            ProductConfigurationTestData.CreateProduct(
                effectiveFrom: currentProductNotEffective
                    ? futureTimestamp
                    : null);

        BankAccount account =
            ProductReassignmentTestData.CreateAccount(
                product: currentProduct,
                status: accountNotOpen
                    ? AccountStatus.Pending
                    : AccountStatus.Open,
                balance: 500.00m);

        AccountProduct destination =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: sameProduct ? 1L : 2L,
                accountTypeId: accountTypeMismatch
                    ? AccountTypeConstants.SavingsId
                    : AccountTypeConstants.CheckingId,
                isAssignable: !destinationNotAssignable,
                allowIndividualCustomers: !individualsNotAllowed,
                minimumBalance: insufficientBalance
                    ? 1000.00m
                    : 0.00m,
                effectiveFrom: destinationProductNotEffective
                    ? futureTimestamp
                    : null);

        DateTimeOffset effectiveAt =
            invalidAssignmentTimestamp
                ? account.ProductEffectiveFrom
                : normalEvaluationTimestamp;

        Assert.Equal(
            expectedResult,
            ProductReassignmentCompatibilityEvaluator.Evaluate(
                account,
                destination,
                effectiveAt));
    }

    [Fact]
    public void Evaluate_ValidatesInvalidInputsBeforeBusinessCompatibility()
    {
        BankAccount account =
            ProductReassignmentTestData.CreateAccount(
                status: AccountStatus.Pending);

        AccountProduct destination =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: account.AccountProductId);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => ProductReassignmentCompatibilityEvaluator.Evaluate(
                account,
                destination,
                DateTimeOffset.MinValue));

        Assert.Equal("effectiveAt", exception.ParamName);
    }

    private static AccountProduct CreateDestinationProduct()
    {
        return ProductConfigurationTestData.CreateProduct(
            accountProductId: 2L);
    }

    private static AccountProduct CreateUnassignedProduct()
    {
        return AccountProduct.Create(
            accountTypeId: AccountTypeConstants.CheckingId,
            productCode: "UNASSIGNED",
            description: "Synthetic unassigned product",
            currencyCode: "USD",
            timestamp: ProductConfigurationTestData.Timestamp);
    }
}
