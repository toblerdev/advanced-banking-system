using ABS.Application.Services;
using ABS.Infrastructure.Repositories;

namespace ABS.UnitTests;

public class AccountsServiceTests{

    private readonly AccountsService _accountsService;

    public AccountsServiceTests()
    {
        var repository = new InMemoryAccountRepository();
        _accountsService = new AccountsService(repository);
    }

    [Fact]
    public void GetAllAccounts_ReturnsSeededAccounts()
    {
        // Act
        var accounts = _accountsService.GetAllAccounts();

        // Assert
        Assert.NotNull(accounts);
        Assert.Equal(2, accounts.Count);
    }

    [Theory]
    [InlineData(1001, "Checking", 2500)]
    [InlineData(1002, "Savings", 5000)]
    public void GetAccountsById_ExistingId_ReturnsCorrectAccount
    (
        int accountId,
        string accountType,
        int expectedBalance
    )
    { 

        // Act
        var account = _accountsService.GetAccountById(accountId);

        // Assert
        Assert.NotNull(account);
        Assert.Equal(accountId, account.AccountId);
        Assert.Equal(accountType, account.AccountType);
        Assert.Equal(expectedBalance, account.Balance);

    }

    [Theory]
    [InlineData(9999)]
    [InlineData(0)]
    [InlineData(-1)]
    public void GetAccountById_NonexistentId_ReturnsNull(int accountId)
    {

        // Act
        var account = _accountsService.GetAccountById(accountId);

        // Assert
        Assert.Null(account);
    }

    [Theory]
    [InlineData("Checking", 2500)]
    [InlineData("Savings", 5000)]
    [InlineData("Mortgage", 0)]
    public void GetTotalBalanceByAccountType_ValidInput_ReturnsTotal(
        string accountType,
        int expectedBalance)
    {

        // Act
        var totalBalance = _accountsService.GetTotalBalanceByAccountType(accountType);

        // Assert
        Assert.Equal((decimal)expectedBalance, totalBalance);
    }


    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void GetTotalBalanceByAccountType_InvalidInput_ThrowsArgumentException(
        string? accountType)
    {

        // Act & Assert

        Assert.Throws<ArgumentException>
        ( 
            () => _accountsService.GetTotalBalanceByAccountType(accountType!)
        );
    }
}