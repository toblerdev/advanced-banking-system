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
            balance: decimal.MaxValue);

        decimal originalBalance = account.Balance;
        var originalUpdatedAt = account.UpdatedAt;

        Assert.Throws<OverflowException>(
            () => account.Deposit(
                1.00m,
                originalUpdatedAt.AddMinutes(1),
                AccountRestrictionEvaluationTestData.CreateSnapshot(
                    accountId: account.AccountId,
                    effectiveAt: originalUpdatedAt.AddMinutes(1))));

        Assert.Equal(originalBalance, account.Balance);
        Assert.Equal(originalUpdatedAt, account.UpdatedAt);
    }
}
