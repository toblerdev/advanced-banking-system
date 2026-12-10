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
