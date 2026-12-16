using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.Enums;
using ABS.Domain.Services;
using Xunit;

namespace ABS.UnitTests;

public sealed class ProductReassignmentCompatibilityEvaluatorTests
{
    [Fact]
    public void Evaluate_ReturnsCompatibleForEligibleDestination()
    {
        BankAccount account =
            ProductReassignmentTestData.CreateAccount();

        AccountProduct destination =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 2L);

        Assert.Equal(
            ProductReassignmentCompatibilityResult.Compatible,
            Evaluate(account, destination));
    }

    [Fact]
    public void Evaluate_RejectsSameProductIdentityAcrossDifferentInstances()
    {
        BankAccount account =
            ProductReassignmentTestData.CreateAccount();

        AccountProduct destination =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: account.AccountProductId);

        Assert.NotSame(account.Product, destination);

        Assert.Equal(
            ProductReassignmentCompatibilityResult.SameProduct,
            Evaluate(account, destination));
    }

    [Theory]
    [InlineData(AccountStatusConstants.PendingId)]
    [InlineData(AccountStatusConstants.DormantId)]
    [InlineData(AccountStatusConstants.ClosedId)]
    [InlineData(AccountStatusConstants.CancelledId)]
    public void Evaluate_RejectsNonOpenAccount(
        long accountStatusId)
    {
        AccountStatus status = accountStatusId switch
        {
            AccountStatusConstants.PendingId =>
                AccountStatus.Pending,

            AccountStatusConstants.DormantId =>
                AccountStatus.Dormant,

            AccountStatusConstants.ClosedId =>
                AccountStatus.Closed,

            AccountStatusConstants.CancelledId =>
                AccountStatus.Cancelled,

            _ => throw new ArgumentOutOfRangeException(
                nameof(accountStatusId))
        };

        BankAccount account =
            ProductReassignmentTestData.CreateAccount(
                status: status);

        AccountProduct destination =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 2L);

        Assert.Equal(
            ProductReassignmentCompatibilityResult.AccountNotOpen,
            Evaluate(account, destination));
    }

    [Fact]
    public void Evaluate_RejectsNonassignableDestination()
    {
        BankAccount account =
            ProductReassignmentTestData.CreateAccount();

        AccountProduct destination =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 2L,
                isAssignable: false);

        Assert.Equal(
            ProductReassignmentCompatibilityResult
                .DestinationNotAssignable,
            Evaluate(account, destination));
    }

    [Fact]
    public void Evaluate_AllowsReassignmentFromNonassignableCurrentProduct()
    {
        AccountProduct currentProduct =
            ProductConfigurationTestData.CreateProduct(
                isAssignable: false);

        BankAccount account =
            ProductReassignmentTestData.CreateAccount(
                product: currentProduct);

        AccountProduct destination =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 2L);

        Assert.Equal(
            ProductReassignmentCompatibilityResult.Compatible,
            Evaluate(account, destination));
    }

    [Fact]
    public void Evaluate_RejectsCurrentProductNotYetEffective()
    {
        AccountProduct currentProduct =
            ProductConfigurationTestData.CreateProduct(
                effectiveFrom:
                    ProductReassignmentTestData.EvaluationTimestamp
                        .AddTicks(1));

        BankAccount account =
            ProductReassignmentTestData.CreateAccount(
                product: currentProduct);

        AccountProduct destination =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 2L);

        Assert.Equal(
            ProductReassignmentCompatibilityResult
                .CurrentProductNotEffective,
            Evaluate(account, destination));
    }

    [Fact]
    public void Evaluate_RejectsDestinationProductNotYetEffective()
    {
        BankAccount account =
            ProductReassignmentTestData.CreateAccount();

        AccountProduct destination =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 2L,
                effectiveFrom:
                    ProductReassignmentTestData.EvaluationTimestamp
                        .AddTicks(1));

        Assert.Equal(
            ProductReassignmentCompatibilityResult
                .DestinationProductNotEffective,
            Evaluate(account, destination));
    }

    [Theory]
    [InlineData(
        AccountTypeConstants.CheckingId,
        AccountTypeConstants.SavingsId)]
    [InlineData(
        AccountTypeConstants.SavingsId,
        AccountTypeConstants.CheckingId)]
    public void Evaluate_RejectsAccountTypeMismatch(
        long currentAccountTypeId,
        long destinationAccountTypeId)
    {
        AccountProduct currentProduct =
            ProductConfigurationTestData.CreateProduct(
                accountTypeId: currentAccountTypeId);

        BankAccount account =
            ProductReassignmentTestData.CreateAccount(
                product: currentProduct);

        AccountProduct destination =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 2L,
                accountTypeId: destinationAccountTypeId);

        Assert.Equal(
            ProductReassignmentCompatibilityResult
                .AccountTypeMismatch,
            Evaluate(account, destination));
    }

    [Fact]
    public void Evaluate_RejectsDestinationThatDoesNotSupportIndividuals()
    {
        BankAccount account =
            ProductReassignmentTestData.CreateAccount();

        AccountProduct destination =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 2L,
                allowIndividualCustomers: false);

        Assert.Equal(
            ProductReassignmentCompatibilityResult
                .IndividualCustomersNotAllowed,
            Evaluate(account, destination));
    }

    [Theory]
    [InlineData(9999,
        ProductReassignmentCompatibilityResult
            .InsufficientMinimumBalance)]
    [InlineData(10000,
        ProductReassignmentCompatibilityResult.Compatible)]
    [InlineData(10001,
        ProductReassignmentCompatibilityResult.Compatible)]
    public void Evaluate_EnforcesDestinationMinimumBalance(
        int balanceInCents,
        ProductReassignmentCompatibilityResult expectedResult)
    {
        BankAccount account =
            ProductReassignmentTestData.CreateAccount(
                balance: balanceInCents / 100.00m);

        AccountProduct destination =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 2L,
                minimumBalance: 100.00m);

        Assert.Equal(
            expectedResult,
            Evaluate(account, destination));
    }

    [Fact]
    public void Evaluate_DoesNotEnforceMinimumOpeningDeposit()
    {
        BankAccount account =
            ProductReassignmentTestData.CreateAccount(
                balance: 500.00m);

        AccountProduct destination =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 2L,
                minimumOpeningDeposit: 1000.00m,
                minimumBalance: 100.00m);

        Assert.Equal(
            ProductReassignmentCompatibilityResult.Compatible,
            Evaluate(account, destination));
    }

    [Fact]
    public void Evaluate_AcceptsZeroBalanceWhenMinimumBalanceIsZero()
    {
        BankAccount account =
            ProductReassignmentTestData.CreateAccount(
                balance: 0.00m);

        AccountProduct destination =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 2L,
                minimumBalance: 0.00m);

        Assert.Equal(
            ProductReassignmentCompatibilityResult.Compatible,
            Evaluate(account, destination));
    }

    [Fact]
    public void Evaluate_DoesNotEnforceOwnershipOrDormancySettings()
    {
        BankAccount account =
            ProductReassignmentTestData.CreateAccount();

        AccountProduct destination =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 2L,
                maxJointOwners: 0,
                maxCoBorrowers: 0,
                dormancyEnabled: true,
                dormancyThresholdDays: 1,
                allowDormantDeposits: false,
                requireDormancyReactivation: true);

        Assert.Equal(
            ProductReassignmentCompatibilityResult.Compatible,
            Evaluate(account, destination));
    }

    [Fact]
    public void Evaluate_DoesNotModifyAccountOrProductAssignment()
    {
        BankAccount account =
            ProductReassignmentTestData.CreateAccount(
                balance: 2500.00m);

        AccountProduct originalProduct = account.Product;
        AccountStatus originalStatus = account.Status;
        long originalAccountId = account.AccountId;
        string originalAccountNumber = account.AccountNumber;
        decimal originalBalance = account.Balance;
        DateTimeOffset originalCreatedAt = account.CreatedAt;
        DateTimeOffset originalUpdatedAt = account.UpdatedAt;

        DateTimeOffset originalProductEffectiveFrom =
            account.ProductEffectiveFrom;

        DateTimeOffset originalStatusEffectiveFrom =
            account.StatusEffectiveFrom;

        AccountProduct destination =
            ProductConfigurationTestData.CreateProduct(
                accountProductId: 2L);

        Assert.Equal(
            ProductReassignmentCompatibilityResult.Compatible,
            Evaluate(account, destination));

        Assert.Same(originalProduct, account.Product);
        Assert.Same(originalStatus, account.Status);
        Assert.Equal(originalAccountId, account.AccountId);
        Assert.Equal(originalAccountNumber, account.AccountNumber);
        Assert.Equal(originalBalance, account.Balance);
        Assert.Equal(originalCreatedAt, account.CreatedAt);
        Assert.Equal(originalUpdatedAt, account.UpdatedAt);

        Assert.Equal(
            originalProductEffectiveFrom,
            account.ProductEffectiveFrom);

        Assert.Equal(
            originalStatusEffectiveFrom,
            account.StatusEffectiveFrom);
    }

    private static ProductReassignmentCompatibilityResult Evaluate(
        BankAccount account,
        AccountProduct destination)
    {
        return ProductReassignmentCompatibilityEvaluator.Evaluate(
            account,
            destination,
            ProductReassignmentTestData.EvaluationTimestamp);
    }
}

internal static class ProductReassignmentTestData
{
    internal static readonly DateTimeOffset EvaluationTimestamp =
        ProductConfigurationTestData.Timestamp.AddDays(2);

    internal static BankAccount CreateAccount(
        AccountProduct? product = null,
        AccountStatus? status = null,
        decimal balance = 500.00m,
        DateTimeOffset? productEffectiveFrom = null,
        DateTimeOffset? updatedAt = null)
    {
        DateTimeOffset createdAt =
            ProductConfigurationTestData.Timestamp;

        return BankAccount.Reconstitute(
            accountId: 1001L,
            accountNumber: "100000001",
            product: product ??
                ProductConfigurationTestData.CreateProduct(),
            status: status ?? AccountStatus.Open,
            balance: balance,
            statusEffectiveFrom: createdAt,
            productEffectiveFrom:
                productEffectiveFrom ?? createdAt,
            createdAt: createdAt,
            updatedAt: updatedAt ?? createdAt.AddDays(1));
    }
}
