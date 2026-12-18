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


public sealed class
    ProductReassignmentCompatibilityEvaluatorMonetaryTests
{
    private static readonly DateTimeOffset CreatedAt =
        new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset EvaluationAt =
        CreatedAt.AddDays(2);

    private static ABS.Domain.Entities.AccountProduct CreateProduct(
        long productId,
        decimal minimumBalance = 0m,
        decimal minimumOpeningDeposit = 0m,
        bool isAssignable = true,
        bool allowIndividualCustomers = true)
    {
        return ABS.Domain.Entities.AccountProduct.Reconstitute(
            accountProductId: productId,
            accountTypeId:
                ABS.Domain.Constants.AccountTypeConstants.CheckingId,
            productCode: $"MONETARY_{productId}",
            description: "Monetary reassignment test product",
            currencyCode: "USD",
            effectiveFrom: CreatedAt,
            createdAt: CreatedAt,
            updatedAt: CreatedAt,
            maxJointOwners: null,
            maxCoBorrowers: null,
            dormancyEnabled: null,
            dormancyThresholdDays: null,
            allowDormantDeposits: null,
            requireDormancyReactivation: null,
            minimumOpeningDeposit: minimumOpeningDeposit,
            minimumBalance: minimumBalance,
            allowOverdraft: false,
            allowIndividualCustomers: allowIndividualCustomers,
            allowOrganizationCustomers: false,
            isAssignable: isAssignable);
    }

    private static ABS.Domain.Entities.BankAccount CreateAccount(
        decimal balance,
        ABS.Domain.Entities.AccountStatus? status = null)
    {
        var product = CreateProduct(101L);

        return ABS.Domain.Entities.BankAccount.Reconstitute(
            accountId: 1001L,
            accountNumber: "0000010001",
            product: product,
            status: status ??
                ABS.Domain.Entities.AccountStatus.Open,
            balance: balance,
            statusEffectiveFrom: CreatedAt,
            productEffectiveFrom: CreatedAt,
            createdAt: CreatedAt,
            updatedAt: CreatedAt);
    }

    public static TheoryData<decimal, decimal, bool>
        MonetaryBoundaryCases =>
        new()
        {
            { 0m, 0m, true },
            { 0m, 0.01m, false },
            { 99.99m, 100m, false },
            { 100m, 100m, true },
            { 100.01m, 100m, true },
            { 100.24m, 100.25m, false },
            { 100.25m, 100.25m, true },
            { 100.26m, 100.25m, true },
            { 100.2500m, 100.25m, true },
            {
                999_999_999_999_999.98m,
                999_999_999_999_999.99m,
                false
            },
            {
                999_999_999_999_999.99m,
                999_999_999_999_999.99m,
                true
            }
        };

    [Theory]
    [MemberData(nameof(MonetaryBoundaryCases))]
    public void Evaluate_EnforcesExactMonetaryBoundaries(
        decimal balance,
        decimal minimumBalance,
        bool expectedCompatible)
    {
        var account = CreateAccount(balance);

        var destination = CreateProduct(
            102L,
            minimumBalance: minimumBalance);

        var expected = expectedCompatible
            ? ABS.Domain.Enums.ProductReassignmentCompatibilityResult
                .Compatible
            : ABS.Domain.Enums.ProductReassignmentCompatibilityResult
                .InsufficientMinimumBalance;

        var result =
            ABS.Domain.Services
                .ProductReassignmentCompatibilityEvaluator
                .Evaluate(account, destination, EvaluationAt);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void Evaluate_AcceptsEquivalentCurrencyDefinitions()
    {
        var account = CreateAccount(100m);

        var destination = CreateProduct(
            102L,
            minimumBalance: 100m);

        Assert.NotSame(
            account.Currency,
            destination.Currency);

        Assert.True(
            account.Currency.HasSameDefinition(
                destination.Currency));

        var result =
            ABS.Domain.Services
                .ProductReassignmentCompatibilityEvaluator
                .Evaluate(account, destination, EvaluationAt);

        Assert.Equal(
            ABS.Domain.Enums.ProductReassignmentCompatibilityResult
                .Compatible,
            result);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Evaluate_PreservesAccountMonetaryAndLifecycleState(
        bool compatible)
    {
        var account = CreateAccount(100.25m);

        var destination = CreateProduct(
            102L,
            minimumBalance: compatible
                ? 100.25m
                : 100.26m);

        var originalBalance = account.CurrentBalance;
        var originalCurrency = account.Currency;
        var originalProduct = account.Product;
        var originalStatus = account.Status;
        var originalAccountId = account.AccountId;
        var originalAccountNumber = account.AccountNumber;
        var originalCreatedAt = account.CreatedAt;
        var originalUpdatedAt = account.UpdatedAt;
        var originalStatusEffectiveFrom =
            account.StatusEffectiveFrom;
        var originalProductEffectiveFrom =
            account.ProductEffectiveFrom;

        var result =
            ABS.Domain.Services
                .ProductReassignmentCompatibilityEvaluator
                .Evaluate(account, destination, EvaluationAt);

        var expected = compatible
            ? ABS.Domain.Enums.ProductReassignmentCompatibilityResult
                .Compatible
            : ABS.Domain.Enums.ProductReassignmentCompatibilityResult
                .InsufficientMinimumBalance;

        Assert.Equal(expected, result);

        Assert.Same(originalBalance, account.CurrentBalance);
        Assert.Same(originalCurrency, account.Currency);
        Assert.Same(originalProduct, account.Product);
        Assert.Same(originalStatus, account.Status);

        Assert.Equal(100.25m, account.Balance);
        Assert.Equal(originalAccountId, account.AccountId);
        Assert.Equal(originalAccountNumber, account.AccountNumber);
        Assert.Equal(originalCreatedAt, account.CreatedAt);
        Assert.Equal(originalUpdatedAt, account.UpdatedAt);

        Assert.Equal(
            originalStatusEffectiveFrom,
            account.StatusEffectiveFrom);

        Assert.Equal(
            originalProductEffectiveFrom,
            account.ProductEffectiveFrom);
    }

    [Fact]
    public void Evaluate_PreservesDestinationMonetaryRequirements()
    {
        var account = CreateAccount(100.25m);

        var destination = CreateProduct(
            102L,
            minimumBalance: 100.25m,
            minimumOpeningDeposit: 500m);

        var originalCurrency = destination.Currency;

        var originalMinimumBalance =
            destination.MinimumBalanceAmount;

        var originalOpeningDeposit =
            destination.MinimumOpeningDepositAmount;

        var originalUpdatedAt = destination.UpdatedAt;

        var result =
            ABS.Domain.Services
                .ProductReassignmentCompatibilityEvaluator
                .Evaluate(account, destination, EvaluationAt);

        Assert.Equal(
            ABS.Domain.Enums.ProductReassignmentCompatibilityResult
                .Compatible,
            result);

        Assert.Same(
            originalCurrency,
            destination.Currency);

        Assert.Same(
            originalMinimumBalance,
            destination.MinimumBalanceAmount);

        Assert.Same(
            originalOpeningDeposit,
            destination.MinimumOpeningDepositAmount);

        Assert.Equal(originalUpdatedAt, destination.UpdatedAt);
    }

    [Fact]
    public void Evaluate_DoesNotEnforceOpeningDepositRequirement()
    {
        var account = CreateAccount(100.25m);

        var destination = CreateProduct(
            102L,
            minimumBalance: 100.25m,
            minimumOpeningDeposit:
                999_999_999_999_999.99m);

        var result =
            ABS.Domain.Services
                .ProductReassignmentCompatibilityEvaluator
                .Evaluate(account, destination, EvaluationAt);

        Assert.Equal(
            ABS.Domain.Enums.ProductReassignmentCompatibilityResult
                .Compatible,
            result);
    }

    [Fact]
    public void Evaluate_AccountStatusPrecedesMinimumBalance()
    {
        var account = CreateAccount(
            0m,
            ABS.Domain.Entities.AccountStatus.Pending);

        var destination = CreateProduct(
            102L,
            minimumBalance: 100m);

        var result =
            ABS.Domain.Services
                .ProductReassignmentCompatibilityEvaluator
                .Evaluate(account, destination, EvaluationAt);

        Assert.Equal(
            ABS.Domain.Enums.ProductReassignmentCompatibilityResult
                .AccountNotOpen,
            result);
    }

    [Fact]
    public void Evaluate_AssignabilityPrecedesMinimumBalance()
    {
        var account = CreateAccount(0m);

        var destination = CreateProduct(
            102L,
            minimumBalance: 100m,
            isAssignable: false);

        var result =
            ABS.Domain.Services
                .ProductReassignmentCompatibilityEvaluator
                .Evaluate(account, destination, EvaluationAt);

        Assert.Equal(
            ABS.Domain.Enums.ProductReassignmentCompatibilityResult
                .DestinationNotAssignable,
            result);
    }

    [Fact]
    public void Evaluate_CustomerEligibilityPrecedesMinimumBalance()
    {
        var account = CreateAccount(0m);

        var destination = CreateProduct(
            102L,
            minimumBalance: 100m,
            allowIndividualCustomers: false);

        var result =
            ABS.Domain.Services
                .ProductReassignmentCompatibilityEvaluator
                .Evaluate(account, destination, EvaluationAt);

        Assert.Equal(
            ABS.Domain.Enums.ProductReassignmentCompatibilityResult
                .IndividualCustomersNotAllowed,
            result);
    }

    [Fact]
    public void Evaluate_MinimumBalancePrecedesAssignmentTimestamp()
    {
        var account = CreateAccount(0m);

        var destination = CreateProduct(
            102L,
            minimumBalance: 100m);

        var result =
            ABS.Domain.Services
                .ProductReassignmentCompatibilityEvaluator
                .Evaluate(
                    account,
                    destination,
                    account.ProductEffectiveFrom);

        Assert.Equal(
            ABS.Domain.Enums.ProductReassignmentCompatibilityResult
                .InsufficientMinimumBalance,
            result);
    }

    [Fact]
    public void Evaluate_RepeatedEvaluationsRemainDeterministic()
    {
        var account = CreateAccount(100.25m);

        var destination = CreateProduct(
            102L,
            minimumBalance: 100.25m);

        var originalBalance = account.CurrentBalance;
        var originalUpdatedAt = account.UpdatedAt;

        for (int index = 0; index < 10; index++)
        {
            var result =
                ABS.Domain.Services
                    .ProductReassignmentCompatibilityEvaluator
                    .Evaluate(
                        account,
                        destination,
                        EvaluationAt);

            Assert.Equal(
                ABS.Domain.Enums
                    .ProductReassignmentCompatibilityResult
                    .Compatible,
                result);
        }

        Assert.Same(originalBalance, account.CurrentBalance);
        Assert.Equal(originalUpdatedAt, account.UpdatedAt);
    }
}
