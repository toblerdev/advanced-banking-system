using ABS.Application.Interfaces;
using ABS.Application.Services;
using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Infrastructure.Repositories;
using ABS.UnitTests.TestData;

namespace ABS.UnitTests;

public class AccountsServiceTests
{
    private readonly AccountsService _accountsService;

    public AccountsServiceTests()
    {
        var repository = new InMemoryAccountRepository();

        _accountsService = new AccountsService(repository);
    }

    [Fact]
    public void GetAllAccounts_ReturnsSeededAccounts()
    {
        var accounts = _accountsService.GetAllAccounts();

        Assert.NotNull(accounts);
        Assert.Equal(2, accounts.Count);
    }

    [Theory]
    [InlineData(1001L, "Checking", 2500)]
    [InlineData(1002L, "Savings", 5000)]
    public void GetAccountById_ExistingId_ReturnsCorrectAccount(
        long accountId,
        string accountType,
        int expectedBalance)
    {
        var account =
            _accountsService.GetAccountById(accountId);

        Assert.NotNull(account);
        Assert.Equal(accountId, account.AccountId);
        Assert.Equal(accountType, account.AccountType);
        Assert.Equal((decimal)expectedBalance, account.Balance);
    }

    [Theory]
    [InlineData(1001L, "0000010001", 101L, 1L, "BASIC_CHECKING")]
    [InlineData(1002L, "0000010002", 102L, 2L, "BASIC_SAVINGS")]
    public void GetAccountById_SeededAccount_ReturnsCorrectProduct(
        long accountId,
        string accountNumber,
        long accountProductId,
        long accountTypeId,
        string productCode)
    {
        var account =
            _accountsService.GetAccountById(accountId);

        Assert.NotNull(account);

        Assert.Equal(accountNumber, account.AccountNumber);
        Assert.Equal(accountProductId, account.AccountProductId);
        Assert.Equal(accountTypeId, account.AccountTypeId);
        Assert.Equal(productCode, account.Product.ProductCode);

        Assert.Equal("USD", account.CurrencyCode);
        Assert.True(account.Product.IsAssignable);
    }

    [Theory]
    [InlineData(1001L)]
    [InlineData(1002L)]
    public void GetAccountById_SeededAccount_HasOpenStatus(
        long accountId)
    {
        var account =
            _accountsService.GetAccountById(accountId);

        Assert.NotNull(account);

        Assert.Equal(
            AccountStatusConstants.OpenId,
            account.AccountStatusId);

        Assert.Same(AccountStatus.Open, account.Status);
    }

    [Theory]
    [InlineData(1001L)]
    [InlineData(1002L)]
    public void GetAccountById_SeededAccount_HasValidAuditFields(
        long accountId)
    {
        var account =
            _accountsService.GetAccountById(accountId);

        Assert.NotNull(account);

        var expectedTimestamp = new DateTimeOffset(
            2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        Assert.Equal(expectedTimestamp, account.CreatedAt);
        Assert.Equal(expectedTimestamp, account.UpdatedAt);

        Assert.Equal(
            expectedTimestamp,
            account.StatusEffectiveFrom);

        Assert.Equal(
            expectedTimestamp,
            account.ProductEffectiveFrom);

        Assert.Equal(TimeSpan.Zero, account.CreatedAt.Offset);
        Assert.Equal(TimeSpan.Zero, account.UpdatedAt.Offset);
        Assert.Equal(TimeSpan.Zero, account.StatusEffectiveFrom.Offset);
        Assert.Equal(TimeSpan.Zero, account.ProductEffectiveFrom.Offset);
    }

    [Theory]
    [InlineData(9999L)]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(2147483648L)]
    [InlineData(3000000000L)]
    [InlineData(long.MaxValue)]
    [InlineData(long.MinValue)]
    public void GetAccountById_NonexistentId_ReturnsNull(
        long accountId)
    {
        var account =
            _accountsService.GetAccountById(accountId);

        Assert.Null(account);
    }

    [Theory]
    [InlineData(2147483648L)]
    [InlineData(3000000000L)]
    [InlineData(long.MaxValue)]
    public void GetAccountById_Existing64BitId_ReturnsCorrectAccount(
        long accountId)
    {
        var expectedAccount =
            BankAccountTestData.RestoreAccount(
                accountId: accountId);

        var repository =
            new TestAccountRepository(expectedAccount);

        var service = new AccountsService(repository);

        var account = service.GetAccountById(accountId);

        Assert.NotNull(account);
        Assert.Equal(accountId, account.AccountId);
        Assert.Same(expectedAccount, account);
    }

    [Theory]
    [InlineData("Checking", 2500)]
    [InlineData("Savings", 5000)]
    [InlineData("Mortgage", 0)]
    public void GetTotalBalanceByAccountType_ValidInput_ReturnsTotal(
        string accountType,
        int expectedBalance)
    {
        var totalBalance =
            _accountsService.GetTotalBalanceByAccountType(
                accountType);

        Assert.Equal((decimal)expectedBalance, totalBalance);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void GetTotalBalanceByAccountType_InvalidInput_ThrowsArgumentException(
        string? accountType)
    {
        Assert.Throws<ArgumentException>(
            () => _accountsService
                .GetTotalBalanceByAccountType(accountType!));
    }

    private sealed class TestAccountRepository
        : IAccountRepository
    {
        private readonly BankAccount _account;

        public TestAccountRepository(BankAccount account)
        {
            _account = account;
        }

        public IReadOnlyList<BankAccount> GetAllAccounts()
        {
            return new[] { _account };
        }

        public BankAccount? GetAccountById(long accountId)
        {
            return _account.AccountId == accountId
                ? _account
                : null;
        }

        public decimal GetTotalBalanceByAccountType(
            string accountType)
        {
            return _account.AccountType == accountType
                ? _account.Balance
                : 0.00m;
        }
    }
}

public sealed class AccountsServiceMonetaryTests
{
    private readonly ABS.Infrastructure.Repositories
        .InMemoryAccountRepository _repository = new();

    private ABS.Application.Services.AccountsService CreateService()
    {
        return new ABS.Application.Services.AccountsService(
            _repository);
    }

    private BankAccount GetAccount(long accountId)
    {
        return _repository.GetAccountById(accountId)
            ?? throw new InvalidOperationException(
                "Expected seeded account was not found.");
    }

    private static void Deposit(
        BankAccount account,
        decimal amount)
    {
        var timestamp = account.UpdatedAt.AddMinutes(1);

        var snapshot = AccountRestrictionEvaluationTestData
            .CreateSnapshot(
                accountId: account.AccountId,
                effectiveAt: timestamp);

        account.Deposit(amount, timestamp, snapshot);
    }

    public static TheoryData<string, decimal> AccountTypeTotals =>
        new()
        {
            { "Checking", 2500.00m },
            { "Savings", 5000.00m },
            { "Mortgage", 0.00m },
            { "Unknown", 0.00m },
            { "checking", 0.00m },
            { "CHECKING", 0.00m },
            { "savings", 0.00m },
            { "SAVINGS", 0.00m },
            { " Checking", 0.00m },
            { "Checking ", 0.00m }
        };

    [Theory]
    [MemberData(nameof(AccountTypeTotals))]
    public void Repository_ReturnsExpectedMonetaryTotal(
        string accountType,
        decimal expected)
    {
        Assert.Equal(
            expected,
            _repository.GetTotalBalanceByAccountType(
                accountType));
    }

    [Theory]
    [MemberData(nameof(AccountTypeTotals))]
    public void Service_ReturnsExpectedMonetaryTotal(
        string accountType,
        decimal expected)
    {
        var service = CreateService();

        Assert.Equal(
            expected,
            service.GetTotalBalanceByAccountType(
                accountType));
    }

    public static TheoryData<decimal> ValidDeposits =>
        new()
        {
            0.01m,
            0.10m,
            0.20m,
            0.25m,
            1.23m,
            100.25m,
            100.2500m
        };

    [Theory]
    [MemberData(nameof(ValidDeposits))]
    public void CheckingDeposit_UpdatesExactTotal(
        decimal amount)
    {
        var account = GetAccount(1001L);

        Deposit(account, amount);

        Assert.Equal(
            2500.00m + amount,
            _repository.GetTotalBalanceByAccountType(
                "Checking"));

        Assert.Equal(
            5000.00m,
            _repository.GetTotalBalanceByAccountType(
                "Savings"));
    }

    [Theory]
    [MemberData(nameof(ValidDeposits))]
    public void SavingsDeposit_UpdatesExactTotal(
        decimal amount)
    {
        var account = GetAccount(1002L);

        Deposit(account, amount);

        Assert.Equal(
            5000.00m + amount,
            _repository.GetTotalBalanceByAccountType(
                "Savings"));

        Assert.Equal(
            2500.00m,
            _repository.GetTotalBalanceByAccountType(
                "Checking"));
    }

    [Fact]
    public void MultipleFractionalDeposits_AggregateExactly()
    {
        var account = GetAccount(1001L);

        Deposit(account, 0.10m);
        Deposit(account, 0.20m);
        Deposit(account, 0.03m);

        Assert.Equal(
            2500.33m,
            CreateService().GetTotalBalanceByAccountType(
                "Checking"));
    }

    [Fact]
    public void DepositsAcrossAccountTypes_RemainIsolated()
    {
        Deposit(GetAccount(1001L), 12.34m);
        Deposit(GetAccount(1002L), 56.78m);

        var service = CreateService();

        Assert.Equal(
            2512.34m,
            service.GetTotalBalanceByAccountType(
                "Checking"));

        Assert.Equal(
            5056.78m,
            service.GetTotalBalanceByAccountType(
                "Savings"));
    }

    [Fact]
    public void MaximumUsdBalance_AggregatesExactly()
    {
        var account = GetAccount(1001L);

        const decimal maximum =
            999_999_999_999_999.99m;

        Deposit(account, maximum - account.Balance);

        Assert.Equal(
            maximum,
            CreateService().GetTotalBalanceByAccountType(
                "Checking"));
    }

    [Fact]
    public void RepeatedAggregation_ReturnsIdenticalTotals()
    {
        Deposit(GetAccount(1001L), 0.37m);

        var service = CreateService();

        for (int index = 0; index < 10; index++)
        {
            Assert.Equal(
                2500.37m,
                service.GetTotalBalanceByAccountType(
                    "Checking"));
        }
    }

    [Fact]
    public void Aggregation_DoesNotMutateAccountState()
    {
        var account = GetAccount(1001L);

        var originalBalance = account.CurrentBalance;
        var originalCurrency = account.Currency;
        var originalUpdatedAt = account.UpdatedAt;
        var originalStatus = account.AccountStatusId;

        _repository.GetTotalBalanceByAccountType(
            "Checking");

        Assert.Same(
            originalBalance,
            account.CurrentBalance);

        Assert.Same(
            originalCurrency,
            account.Currency);

        Assert.Equal(
            originalUpdatedAt,
            account.UpdatedAt);

        Assert.Equal(
            originalStatus,
            account.AccountStatusId);
    }

    public static TheoryData<decimal> InvalidDeposits =>
        new()
        {
            0.001m,
            0.005m,
            0.009m,
            1.234m,
            100.125m
        };

    [Theory]
    [MemberData(nameof(InvalidDeposits))]
    public void InvalidPrecisionDeposit_PreservesTotal(
        decimal amount)
    {
        var account = GetAccount(1001L);
        var originalBalance = account.CurrentBalance;
        var originalUpdatedAt = account.UpdatedAt;

        Assert.Throws<ArgumentException>(
            () => Deposit(account, amount));

        Assert.Equal(
            2500.00m,
            _repository.GetTotalBalanceByAccountType(
                "Checking"));

        Assert.Same(
            originalBalance,
            account.CurrentBalance);

        Assert.Equal(
            originalUpdatedAt,
            account.UpdatedAt);
    }

    [Fact]
    public void OverflowingDeposit_PreservesTotal()
    {
        var account = GetAccount(1001L);

        const decimal maximum =
            999_999_999_999_999.99m;

        Deposit(account, maximum - account.Balance);

        var originalBalance = account.CurrentBalance;
        var originalUpdatedAt = account.UpdatedAt;

        Assert.Throws<OverflowException>(
            () => Deposit(account, 0.01m));

        Assert.Equal(
            maximum,
            _repository.GetTotalBalanceByAccountType(
                "Checking"));

        Assert.Same(
            originalBalance,
            account.CurrentBalance);

        Assert.Equal(
            originalUpdatedAt,
            account.UpdatedAt);
    }

    [Fact]
    public void SeparateRepositories_MaintainIndependentBalances()
    {
        var otherRepository =
            new ABS.Infrastructure.Repositories
                .InMemoryAccountRepository();

        Deposit(GetAccount(1001L), 25.50m);

        Assert.Equal(
            2525.50m,
            _repository.GetTotalBalanceByAccountType(
                "Checking"));

        Assert.Equal(
            2500.00m,
            otherRepository.GetTotalBalanceByAccountType(
                "Checking"));
    }
}
