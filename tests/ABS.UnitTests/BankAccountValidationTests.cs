using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.UnitTests.TestData;

namespace ABS.UnitTests;

public class BankAccountValidationTests
{
    // Account creation validation

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(" 1001")]
    [InlineData("1001 ")]
    [InlineData("10 01")]
    [InlineData("ABC123")]
    [InlineData("1001-01")]
    [InlineData("1001.01")]
    [InlineData("+1001")]
    [InlineData("１２３４")]
    [InlineData("١٢٣٤")]
    [InlineData("123456789012345678901")]
    public void Create_InvalidAccountNumber_ThrowsArgumentException(
        string? accountNumber)
    {
        var product = BankAccountTestData.CreateProduct();

        var exception = Assert.Throws<ArgumentException>(
            () => BankAccount.Create(
                accountNumber!,
                product,
                BankAccountTestData.AccountCreatedAt));

        Assert.Equal("accountNumber", exception.ParamName);
    }

    [Fact]
    public void Create_NullProduct_ThrowsArgumentNullException()
    {
        var exception = Assert.Throws<ArgumentNullException>(
            () => BankAccount.Create(
                BankAccountTestData.DefaultAccountNumber,
                null!,
                BankAccountTestData.AccountCreatedAt));

        Assert.Equal("product", exception.ParamName);
    }

    [Fact]
    public void Create_UnassignedProduct_ThrowsArgumentException()
    {
        var product = AccountProduct.Create(
            AccountTypeConstants.CheckingId,
            "BASIC_CHECKING",
            "Basic Checking",
            "USD",
            BankAccountTestData.ProductCreatedAt);

        var exception = Assert.Throws<ArgumentException>(
            () => BankAccount.Create(
                BankAccountTestData.DefaultAccountNumber,
                product,
                BankAccountTestData.AccountCreatedAt));

        Assert.Equal("product", exception.ParamName);
    }

    [Fact]
    public void Create_NonassignableProduct_ThrowsArgumentException()
    {
        var product = BankAccountTestData.CreateProduct(
            isAssignable: false);

        var exception = Assert.Throws<ArgumentException>(
            () => BankAccount.Create(
                BankAccountTestData.DefaultAccountNumber,
                product,
                BankAccountTestData.AccountCreatedAt));

        Assert.Equal("product", exception.ParamName);
    }

    [Fact]
    public void Create_FutureEffectiveProduct_ThrowsArgumentException()
    {
        var timestamp =
            BankAccountTestData.AccountCreatedAt;

        var product = BankAccountTestData.CreateProduct(
            effectiveFrom: timestamp.AddDays(1));

        var exception = Assert.Throws<ArgumentException>(
            () => BankAccount.Create(
                BankAccountTestData.DefaultAccountNumber,
                product,
                timestamp));

        Assert.Equal("product", exception.ParamName);
    }

    // Account reconstitution validation

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(-1001L)]
    [InlineData(long.MinValue)]
    public void Reconstitute_InvalidIdentity_ThrowsArgumentOutOfRangeException(
        long accountId)
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => BankAccountTestData.RestoreAccount(
                    accountId: accountId));

        Assert.Equal("accountId", exception.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("ABC123")]
    [InlineData("1001-01")]
    [InlineData("１２３４")]
    [InlineData("123456789012345678901")]
    public void Reconstitute_InvalidAccountNumber_ThrowsArgumentException(
        string? accountNumber)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => BankAccountTestData.RestoreAccount(
                accountNumber: accountNumber!));

        Assert.Equal("accountNumber", exception.ParamName);
    }

    [Fact]
    public void Reconstitute_NullProduct_ThrowsArgumentNullException()
    {
        var timestamp =
            BankAccountTestData.AccountCreatedAt;

        var exception = Assert.Throws<ArgumentNullException>(
            () => BankAccount.Reconstitute(
                accountId: 1001L,
                accountNumber: "0000010001",
                product: null!,
                status: AccountStatus.Open,
                balance: 2500.00m,
                statusEffectiveFrom: timestamp,
                productEffectiveFrom: timestamp,
                createdAt: timestamp,
                updatedAt: timestamp));

        Assert.Equal("product", exception.ParamName);
    }

    [Fact]
    public void Reconstitute_UnassignedProduct_ThrowsArgumentException()
    {
        var product = AccountProduct.Create(
            AccountTypeConstants.CheckingId,
            "BASIC_CHECKING",
            "Basic Checking",
            "USD",
            BankAccountTestData.ProductCreatedAt);

        var exception = Assert.Throws<ArgumentException>(
            () => BankAccountTestData.RestoreAccount(
                product: product));

        Assert.Equal("product", exception.ParamName);
    }

    [Fact]
    public void Reconstitute_NullStatus_ThrowsArgumentNullException()
    {
        var timestamp =
            BankAccountTestData.AccountCreatedAt;

        var exception = Assert.Throws<ArgumentNullException>(
            () => BankAccount.Reconstitute(
                accountId: 1001L,
                accountNumber: "0000010001",
                product: BankAccountTestData.CreateProduct(),
                status: null!,
                balance: 2500.00m,
                statusEffectiveFrom: timestamp,
                productEffectiveFrom: timestamp,
                createdAt: timestamp,
                updatedAt: timestamp));

        Assert.Equal("status", exception.ParamName);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-500)]
    [InlineData(-2500)]
    public void Reconstitute_NegativeBalance_ThrowsArgumentOutOfRangeException(
        int balance)
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => BankAccountTestData.RestoreAccount(
                    balance: balance));

        Assert.Equal("balance", exception.ParamName);
    }

    // Timestamp validation

    [Fact]
    public void Reconstitute_UpdatedBeforeCreated_ThrowsArgumentOutOfRangeException()
    {
        var timestamp =
            BankAccountTestData.AccountCreatedAt;

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => BankAccountTestData.RestoreAccount(
                    updatedAt: timestamp.AddTicks(-1)));

        Assert.Equal("updatedAt", exception.ParamName);
    }

    [Fact]
    public void Reconstitute_StatusEffectiveBeforeCreated_ThrowsArgumentOutOfRangeException()
    {
        var timestamp =
            BankAccountTestData.AccountCreatedAt;

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => BankAccountTestData.RestoreAccount(
                    statusEffectiveFrom: timestamp.AddTicks(-1)));

        Assert.Equal(
            "statusEffectiveFrom",
            exception.ParamName);
    }

    [Fact]
    public void Reconstitute_StatusEffectiveAfterUpdated_ThrowsArgumentOutOfRangeException()
    {
        var timestamp =
            BankAccountTestData.AccountCreatedAt;

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => BankAccountTestData.RestoreAccount(
                    statusEffectiveFrom: timestamp.AddTicks(1)));

        Assert.Equal(
            "statusEffectiveFrom",
            exception.ParamName);
    }

    [Fact]
    public void Reconstitute_ProductEffectiveBeforeCreated_ThrowsArgumentOutOfRangeException()
    {
        var timestamp =
            BankAccountTestData.AccountCreatedAt;

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => BankAccountTestData.RestoreAccount(
                    productEffectiveFrom: timestamp.AddTicks(-1)));

        Assert.Equal(
            "productEffectiveFrom",
            exception.ParamName);
    }

    [Fact]
    public void Reconstitute_ProductEffectiveAfterUpdated_ThrowsArgumentOutOfRangeException()
    {
        var timestamp =
            BankAccountTestData.AccountCreatedAt;

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => BankAccountTestData.RestoreAccount(
                    productEffectiveFrom: timestamp.AddTicks(1)));

        Assert.Equal(
            "productEffectiveFrom",
            exception.ParamName);
    }

    // Deposit validation

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-500)]
    public void Deposit_InvalidAmount_ThrowsAndPreservesState(
        int amount)
    {
        var account = BankAccountTestData.RestoreAccount();

        decimal originalBalance = account.Balance;
        var originalUpdatedAt = account.UpdatedAt;

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => account.Deposit(
                    amount,
                    originalUpdatedAt.AddMinutes(1),
                    AccountRestrictionEvaluationTestData.CreateSnapshot(
                        accountId: account.AccountId,
                        effectiveAt: originalUpdatedAt.AddMinutes(1))));

        Assert.Equal("amount", exception.ParamName);
        Assert.Equal(originalBalance, account.Balance);
        Assert.Equal(originalUpdatedAt, account.UpdatedAt);
    }

    [Theory]
    [InlineData(AccountStatusConstants.PendingId)]
    [InlineData(AccountStatusConstants.DormantId)]
    [InlineData(AccountStatusConstants.ClosedId)]
    [InlineData(AccountStatusConstants.CancelledId)]
    public void Deposit_ProhibitedStatus_ThrowsAndPreservesState(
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

        var account = BankAccountTestData.RestoreAccount(
            status: status,
            balance: status == AccountStatus.Dormant
                ? 2500.00m
                : 0.00m);

        decimal originalBalance = account.Balance;
        var originalUpdatedAt = account.UpdatedAt;

        Assert.Throws<InvalidOperationException>(
            () => account.Deposit(
                100.00m,
                originalUpdatedAt.AddMinutes(1),
                AccountRestrictionEvaluationTestData.CreateSnapshot(
                    accountId: account.AccountId,
                    effectiveAt: originalUpdatedAt.AddMinutes(1))));

        Assert.Equal(originalBalance, account.Balance);
        Assert.Equal(originalUpdatedAt, account.UpdatedAt);
        Assert.Equal(accountStatusId, account.AccountStatusId);
    }

    [Fact]
    public void Deposit_StaleTimestamp_ThrowsAndPreservesState()
    {
        var account = BankAccountTestData.RestoreAccount();

        decimal originalBalance = account.Balance;
        var originalUpdatedAt = account.UpdatedAt;

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => account.Deposit(
                    100.00m,
                    originalUpdatedAt.AddTicks(-1),
                    AccountRestrictionEvaluationTestData.CreateSnapshot(
                        accountId: account.AccountId,
                        effectiveAt: originalUpdatedAt.AddTicks(-1))));

        Assert.Equal("timestamp", exception.ParamName);
        Assert.Equal(originalBalance, account.Balance);
        Assert.Equal(originalUpdatedAt, account.UpdatedAt);
    }

    [Fact]
    public void Deposit_BalanceOverflow_ThrowsAndPreservesState()
    {
        var account = BankAccountTestData.RestoreAccount(
            balance: 999_999_999_999_999.99m);

        decimal originalBalance = account.Balance;
        var originalCurrentBalance = account.CurrentBalance;
        var originalUpdatedAt = account.UpdatedAt;

        Assert.Throws<OverflowException>(
            () => account.Deposit(
                0.01m,
                originalUpdatedAt.AddMinutes(1),
                AccountRestrictionEvaluationTestData.CreateSnapshot(
                    accountId: account.AccountId,
                    effectiveAt: originalUpdatedAt.AddMinutes(1))));

        Assert.Equal(originalBalance, account.Balance);
        Assert.Same(
            originalCurrentBalance,
            account.CurrentBalance);
        Assert.Equal(originalUpdatedAt, account.UpdatedAt);
    }
}


public sealed class BankAccountMonetaryValidationTests
{
    public static TheoryData<decimal> InvalidPrecisionAmounts =>
        new()
        {
            0.001m,
            0.009m,
            0.0001m,
            0.00001m,
            1.005m,
            100.251m,
            100.255m,
            100.9999m,
            999_999_999_999_999.991m,
            999_999_999_999_999.9999m
        };

    [Theory]
    [MemberData(nameof(InvalidPrecisionAmounts))]
    public void Reconstitute_RejectsInvalidBalancePrecision(
        decimal balance)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => BankAccountTestData.RestoreAccount(
                balance: balance));

        Assert.Equal("balance", exception.ParamName);
    }

    [Theory]
    [MemberData(nameof(InvalidPrecisionAmounts))]
    public void Deposit_RejectsInvalidPrecisionAndPreservesState(
        decimal amount)
    {
        var account =
            BankAccountTestData.RestoreAccount(
                balance: 100m);

        var originalBalance = account.CurrentBalance;
        var originalUpdatedAt = account.UpdatedAt;
        var originalStatus = account.Status;
        var originalCurrency = account.Currency;
        var timestamp = originalUpdatedAt.AddMinutes(1);

        var exception = Assert.Throws<ArgumentException>(
            () => account.Deposit(
                amount,
                timestamp,
                AccountRestrictionEvaluationTestData.CreateSnapshot(
                    accountId: account.AccountId,
                    effectiveAt: timestamp)));

        Assert.Equal("amount", exception.ParamName);

        Assert.Same(
            originalBalance,
            account.CurrentBalance);

        Assert.Equal(100m, account.Balance);
        Assert.Equal(originalUpdatedAt, account.UpdatedAt);
        Assert.Same(originalStatus, account.Status);
        Assert.Same(originalCurrency, account.Currency);
    }

    public static TheoryData<decimal> ExcessiveAmounts =>
        new()
        {
            1_000_000_000_000_000m,
            1_000_000_000_000_000.01m,
            10_000_000_000_000_000m,
            decimal.MaxValue
        };

    [Theory]
    [MemberData(nameof(ExcessiveAmounts))]
    public void Reconstitute_RejectsExcessiveBalance(
        decimal balance)
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => BankAccountTestData.RestoreAccount(
                    balance: balance));

        Assert.Equal("balance", exception.ParamName);
    }

    [Theory]
    [MemberData(nameof(ExcessiveAmounts))]
    public void Deposit_RejectsExcessiveAmountAndPreservesState(
        decimal amount)
    {
        var account =
            BankAccountTestData.RestoreAccount(
                balance: 100m);

        var originalBalance = account.CurrentBalance;
        var originalUpdatedAt = account.UpdatedAt;
        var timestamp = originalUpdatedAt.AddMinutes(1);

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => account.Deposit(
                    amount,
                    timestamp,
                    AccountRestrictionEvaluationTestData.CreateSnapshot(
                        accountId: account.AccountId,
                        effectiveAt: timestamp)));

        Assert.Equal("amount", exception.ParamName);

        Assert.Same(
            originalBalance,
            account.CurrentBalance);

        Assert.Equal(100m, account.Balance);
        Assert.Equal(originalUpdatedAt, account.UpdatedAt);
    }

    public static TheoryData<decimal> NegativeBalances =>
        new()
        {
            -0.001m,
            -0.01m,
            -1m,
            -999_999_999_999_999.99m,
            decimal.MinValue
        };

    [Theory]
    [MemberData(nameof(NegativeBalances))]
    public void Reconstitute_RejectsNegativeBalance(
        decimal balance)
    {
        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => BankAccountTestData.RestoreAccount(
                    balance: balance));

        Assert.Equal("balance", exception.ParamName);
    }

    public static TheoryData<decimal> NonPositiveDeposits =>
        new()
        {
            0m,
            0.0000m,
            -0.001m,
            -0.01m,
            -100m,
            decimal.MinValue
        };

    [Theory]
    [MemberData(nameof(NonPositiveDeposits))]
    public void Deposit_RejectsNonPositiveAmountAndPreservesMoney(
        decimal amount)
    {
        var account =
            BankAccountTestData.RestoreAccount(
                balance: 100m);

        var originalBalance = account.CurrentBalance;
        var originalUpdatedAt = account.UpdatedAt;
        var timestamp = originalUpdatedAt.AddMinutes(1);

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => account.Deposit(
                    amount,
                    timestamp,
                    AccountRestrictionEvaluationTestData.CreateSnapshot(
                        accountId: account.AccountId,
                        effectiveAt: timestamp)));

        Assert.Equal("amount", exception.ParamName);

        Assert.Same(
            originalBalance,
            account.CurrentBalance);

        Assert.Equal(originalUpdatedAt, account.UpdatedAt);
    }

    public static TheoryData<decimal, decimal> OverflowCases =>
        new()
        {
            { 999_999_999_999_999.99m, 0.01m },
            { 999_999_999_999_999.98m, 0.02m },
            { 999_999_999_999_999.00m, 1m },
            { 0.01m, 999_999_999_999_999.99m },
            {
                999_999_999_999_999.99m,
                999_999_999_999_999.99m
            }
        };

    [Theory]
    [MemberData(nameof(OverflowCases))]
    public void Deposit_RejectsResultingBalanceOverflow(
        decimal balance,
        decimal amount)
    {
        var account =
            BankAccountTestData.RestoreAccount(
                balance: balance);

        var originalBalance = account.CurrentBalance;
        var originalUpdatedAt = account.UpdatedAt;
        var originalCurrency = account.Currency;
        var timestamp = originalUpdatedAt.AddMinutes(1);

        Assert.Throws<OverflowException>(
            () => account.Deposit(
                amount,
                timestamp,
                AccountRestrictionEvaluationTestData.CreateSnapshot(
                    accountId: account.AccountId,
                    effectiveAt: timestamp)));

        Assert.Equal(balance, account.Balance);

        Assert.Same(
            originalBalance,
            account.CurrentBalance);

        Assert.Same(originalCurrency, account.Currency);
        Assert.Equal(originalUpdatedAt, account.UpdatedAt);
    }

    [Fact]
    public void Deposit_StaleTimestampPrecedesPrecisionValidation()
    {
        var account =
            BankAccountTestData.RestoreAccount();

        var originalBalance = account.CurrentBalance;
        var originalUpdatedAt = account.UpdatedAt;
        var timestamp = originalUpdatedAt.AddTicks(-1);

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => account.Deposit(
                    100.251m,
                    timestamp,
                    AccountRestrictionEvaluationTestData.CreateSnapshot(
                        accountId: account.AccountId,
                        effectiveAt: timestamp)));

        Assert.Equal("timestamp", exception.ParamName);

        Assert.Same(
            originalBalance,
            account.CurrentBalance);

        Assert.Equal(originalUpdatedAt, account.UpdatedAt);
    }

    [Fact]
    public void Deposit_AccountStatusPrecedesPrecisionValidation()
    {
        var account =
            BankAccountTestData.RestoreAccount(
                status: ABS.Domain.Entities.AccountStatus.Pending,
                balance: 0m);

        var originalBalance = account.CurrentBalance;
        var originalUpdatedAt = account.UpdatedAt;
        var timestamp = originalUpdatedAt.AddMinutes(1);

        Assert.Throws<InvalidOperationException>(
            () => account.Deposit(
                100.251m,
                timestamp,
                AccountRestrictionEvaluationTestData.CreateSnapshot(
                    accountId: account.AccountId,
                    effectiveAt: timestamp)));

        Assert.Same(
            originalBalance,
            account.CurrentBalance);

        Assert.Equal(originalUpdatedAt, account.UpdatedAt);
    }

    [Fact]
    public void Deposit_NullSnapshotPrecedesPrecisionValidation()
    {
        var account =
            BankAccountTestData.RestoreAccount();

        var originalBalance = account.CurrentBalance;
        var originalUpdatedAt = account.UpdatedAt;

        var exception =
            Assert.Throws<ArgumentNullException>(
                () => account.Deposit(
                    100.251m,
                    originalUpdatedAt.AddMinutes(1),
                    null!));

        Assert.Equal(
            "restrictionSnapshot",
            exception.ParamName);

        Assert.Same(
            originalBalance,
            account.CurrentBalance);

        Assert.Equal(originalUpdatedAt, account.UpdatedAt);
    }

    [Fact]
    public void Deposit_MismatchedSnapshotPrecedesPrecisionValidation()
    {
        var account =
            BankAccountTestData.RestoreAccount();

        var originalBalance = account.CurrentBalance;
        var originalUpdatedAt = account.UpdatedAt;
        var timestamp = originalUpdatedAt.AddMinutes(1);

        Assert.Throws<InvalidOperationException>(
            () => account.Deposit(
                100.251m,
                timestamp,
                AccountRestrictionEvaluationTestData.CreateSnapshot(
                    accountId: account.AccountId + 1L,
                    effectiveAt: timestamp)));

        Assert.Same(
            originalBalance,
            account.CurrentBalance);

        Assert.Equal(originalUpdatedAt, account.UpdatedAt);
    }

    [Fact]
    public void Deposit_ValidRequestSucceedsAfterRejectedRequest()
    {
        var account =
            BankAccountTestData.RestoreAccount(
                balance: 100m);

        var originalBalance = account.CurrentBalance;
        var timestamp = account.UpdatedAt.AddMinutes(1);

        var snapshot =
            AccountRestrictionEvaluationTestData.CreateSnapshot(
                accountId: account.AccountId,
                effectiveAt: timestamp);

        Assert.Throws<ArgumentException>(
            () => account.Deposit(
                25.251m,
                timestamp,
                snapshot));

        Assert.Same(
            originalBalance,
            account.CurrentBalance);

        account.Deposit(
            25.25m,
            timestamp,
            snapshot);

        Assert.Equal(125.25m, account.Balance);
        Assert.Equal(100m, originalBalance.Amount);
        Assert.NotSame(originalBalance, account.CurrentBalance);
        Assert.Equal(timestamp, account.UpdatedAt);
    }
}
