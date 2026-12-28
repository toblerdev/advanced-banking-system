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
    public async Task GetAllAccounts_ReturnsSeededAccounts()
    {
        var accounts = await _accountsService.GetAllAccountsAsync();

        Assert.NotNull(accounts);
        Assert.Equal(2, accounts.Count);
    }

    [Theory]
    [InlineData(1001L, "Checking", 2500)]
    [InlineData(1002L, "Savings", 5000)]
    public async Task GetAccountById_ExistingId_ReturnsCorrectAccount(
        long accountId,
        string accountType,
        int expectedBalance)
    {
        var account =
            await _accountsService.GetAccountByIdAsync(accountId);

        Assert.NotNull(account);
        Assert.Equal(accountId, account.AccountId);
        Assert.Equal(accountType, account.AccountType);
        Assert.Equal((decimal)expectedBalance, account.Balance);
    }

    [Theory]
    [InlineData(1001L, "0000010001", 101L, 1L, "BASIC_CHECKING")]
    [InlineData(1002L, "0000010002", 102L, 2L, "BASIC_SAVINGS")]
    public async Task GetAccountById_SeededAccount_ReturnsCorrectProduct(
        long accountId,
        string accountNumber,
        long accountProductId,
        long accountTypeId,
        string productCode)
    {
        var account =
            await _accountsService.GetAccountByIdAsync(accountId);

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
    public async Task GetAccountById_SeededAccount_HasOpenStatus(
        long accountId)
    {
        var account =
            await _accountsService.GetAccountByIdAsync(accountId);

        Assert.NotNull(account);

        Assert.Equal(
            AccountStatusConstants.OpenId,
            account.AccountStatusId);

        Assert.Same(AccountStatus.Open, account.Status);
    }

    [Theory]
    [InlineData(1001L)]
    [InlineData(1002L)]
    public async Task GetAccountById_SeededAccount_HasValidAuditFields(
        long accountId)
    {
        var account =
            await _accountsService.GetAccountByIdAsync(accountId);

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
    public async Task GetAccountById_NonexistentId_ReturnsNull(
        long accountId)
    {
        var account =
            await _accountsService.GetAccountByIdAsync(accountId);

        Assert.Null(account);
    }

    [Theory]
    [InlineData(2147483648L)]
    [InlineData(3000000000L)]
    [InlineData(long.MaxValue)]
    public async Task GetAccountById_Existing64BitId_ReturnsCorrectAccount(
        long accountId)
    {
        var expectedAccount =
            BankAccountTestData.RestoreAccount(
                accountId: accountId);

        var repository =
            new TestAccountRepository(expectedAccount);

        var service = new AccountsService(repository);

        var account = await service.GetAccountByIdAsync(accountId);

        Assert.NotNull(account);
        Assert.Equal(accountId, account.AccountId);
        Assert.Same(expectedAccount, account);
    }

    [Theory]
    [InlineData("Checking", 2500)]
    [InlineData("Savings", 5000)]
    [InlineData("Mortgage", 0)]
    public async Task GetTotalBalanceByAccountType_ValidInput_ReturnsTotal(
        string accountType,
        int expectedBalance)
    {
        var totalBalance =
            await _accountsService.GetTotalBalanceByAccountTypeAsync(
                accountType);

        Assert.Equal((decimal)expectedBalance, totalBalance);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public async Task GetTotalBalanceByAccountType_InvalidInput_ThrowsArgumentException(
        string? accountType)
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => _accountsService
                .GetTotalBalanceByAccountTypeAsync(accountType!));
    }

    private sealed class TestAccountRepository
        : IAccountRepository
    {
        private readonly BankAccount _account;

        public TestAccountRepository(BankAccount account)
        {
            _account = account;
        }

        public Task<IReadOnlyList<BankAccount>> GetAllAccountsAsync(
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<IReadOnlyList<BankAccount>>(
                new[] { _account });
        }

        public Task<BankAccount?> GetAccountByIdAsync(
            long accountId,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<BankAccount?>(
                _account.AccountId == accountId ? _account : null);
        }

        public Task<decimal> GetTotalBalanceByAccountTypeAsync(
            string accountType,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(
                _account.AccountType == accountType
                    ? _account.Balance : 0.00m);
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

    private async Task<BankAccount> GetAccount(long accountId)
    {
        return await _repository.GetAccountByIdAsync(accountId)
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
    public async Task Repository_ReturnsExpectedMonetaryTotal(
        string accountType,
        decimal expected)
    {
        Assert.Equal(
            expected,
            await _repository.GetTotalBalanceByAccountTypeAsync(
                accountType));
    }

    [Theory]
    [MemberData(nameof(AccountTypeTotals))]
    public async Task Service_ReturnsExpectedMonetaryTotal(
        string accountType,
        decimal expected)
    {
        var service = CreateService();

        Assert.Equal(
            expected,
            await service.GetTotalBalanceByAccountTypeAsync(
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
    public async Task CheckingDeposit_UpdatesExactTotal(
        decimal amount)
    {
        var account = await GetAccount(1001L);

        Deposit(account, amount);

        Assert.Equal(
            2500.00m + amount,
            await _repository.GetTotalBalanceByAccountTypeAsync(
                "Checking"));

        Assert.Equal(
            5000.00m,
            await _repository.GetTotalBalanceByAccountTypeAsync(
                "Savings"));
    }

    [Theory]
    [MemberData(nameof(ValidDeposits))]
    public async Task SavingsDeposit_UpdatesExactTotal(
        decimal amount)
    {
        var account = await GetAccount(1002L);

        Deposit(account, amount);

        Assert.Equal(
            5000.00m + amount,
            await _repository.GetTotalBalanceByAccountTypeAsync(
                "Savings"));

        Assert.Equal(
            2500.00m,
            await _repository.GetTotalBalanceByAccountTypeAsync(
                "Checking"));
    }

    [Fact]
    public async Task MultipleFractionalDeposits_AggregateExactly()
    {
        var account = await GetAccount(1001L);

        Deposit(account, 0.10m);
        Deposit(account, 0.20m);
        Deposit(account, 0.03m);

        Assert.Equal(
            2500.33m,
            await CreateService().GetTotalBalanceByAccountTypeAsync(
                "Checking"));
    }

    [Fact]
    public async Task DepositsAcrossAccountTypes_RemainIsolated()
    {
        Deposit(await GetAccount(1001L), 12.34m);
        Deposit(await GetAccount(1002L), 56.78m);

        var service = CreateService();

        Assert.Equal(
            2512.34m,
            await service.GetTotalBalanceByAccountTypeAsync(
                "Checking"));

        Assert.Equal(
            5056.78m,
            await service.GetTotalBalanceByAccountTypeAsync(
                "Savings"));
    }

    [Fact]
    public async Task MaximumUsdBalance_AggregatesExactly()
    {
        var account = await GetAccount(1001L);

        const decimal maximum =
            999_999_999_999_999.99m;

        Deposit(account, maximum - account.Balance);

        Assert.Equal(
            maximum,
            await CreateService().GetTotalBalanceByAccountTypeAsync(
                "Checking"));
    }

    [Fact]
    public async Task RepeatedAggregation_ReturnsIdenticalTotals()
    {
        Deposit(await GetAccount(1001L), 0.37m);

        var service = CreateService();

        for (int index = 0; index < 10; index++)
        {
            Assert.Equal(
                2500.37m,
                await service.GetTotalBalanceByAccountTypeAsync(
                    "Checking"));
        }
    }

    [Fact]
    public async Task Aggregation_DoesNotMutateAccountState()
    {
        var account = await GetAccount(1001L);

        var originalBalance = account.CurrentBalance;
        var originalCurrency = account.Currency;
        var originalUpdatedAt = account.UpdatedAt;
        var originalStatus = account.AccountStatusId;

        await _repository.GetTotalBalanceByAccountTypeAsync(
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
    public async Task InvalidPrecisionDeposit_PreservesTotal(
        decimal amount)
    {
        var account = await GetAccount(1001L);
        var originalBalance = account.CurrentBalance;
        var originalUpdatedAt = account.UpdatedAt;

        Assert.Throws<ArgumentException>(
            () => Deposit(account, amount));

        Assert.Equal(
            2500.00m,
            await _repository.GetTotalBalanceByAccountTypeAsync(
                "Checking"));

        Assert.Same(
            originalBalance,
            account.CurrentBalance);

        Assert.Equal(
            originalUpdatedAt,
            account.UpdatedAt);
    }

    [Fact]
    public async Task OverflowingDeposit_PreservesTotal()
    {
        var account = await GetAccount(1001L);

        const decimal maximum =
            999_999_999_999_999.99m;

        Deposit(account, maximum - account.Balance);

        var originalBalance = account.CurrentBalance;
        var originalUpdatedAt = account.UpdatedAt;

        Assert.Throws<OverflowException>(
            () => Deposit(account, 0.01m));

        Assert.Equal(
            maximum,
            await _repository.GetTotalBalanceByAccountTypeAsync(
                "Checking"));

        Assert.Same(
            originalBalance,
            account.CurrentBalance);

        Assert.Equal(
            originalUpdatedAt,
            account.UpdatedAt);
    }

    [Fact]
    public async Task SeparateRepositories_MaintainIndependentBalances()
    {
        var otherRepository =
            new ABS.Infrastructure.Repositories
                .InMemoryAccountRepository();

        Deposit(await GetAccount(1001L), 25.50m);

        Assert.Equal(
            2525.50m,
            await _repository.GetTotalBalanceByAccountTypeAsync(
                "Checking"));

        Assert.Equal(
            2500.00m,
            await otherRepository.GetTotalBalanceByAccountTypeAsync(
                "Checking"));
    }
}
