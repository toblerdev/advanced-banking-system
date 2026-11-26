using ABS.Api.Services;
using Microsoft.VisualBasic;

namespace ABS.UnitTests;

public class AccountsServiceTests
{
    [Fact]
    public void GetAllAccounts_ReturnsSeededAccounts()
    {
        // Arrange
        var accountsService = new AccountsService();

        // Act
        var accounts = accountsService.GetAllAccounts();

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
        // Arrange
        var accountsService = new AccountsService();

        // Act
        var account = accountsService.GetAccountById(accountId);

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
        // Arrange
        var accountsService = new AccountsService();

        // Act
        var account = accountsService.GetAccountById(accountId);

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
        // Arrange
        var accountsService = new AccountsService();

        // Act
        var totalBalance = accountsService.GetTotalBalanceByAccountType(accountType);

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
        // Arrange
        var accountsService = new AccountsService();

        // Act & Assert

        Assert.Throws<ArgumentException>
        ( 
            () => accountsService.GetTotalBalanceByAccountType(accountType!)
        );
    }






}