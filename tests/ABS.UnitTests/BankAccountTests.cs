using ABS.Domain.Entities;

namespace ABS.UnitTests;

public class BankAccountTests
{
    [Fact]
    public void Constructor_ValidInput_CreatesAccount()
    {
        // Arrange
        int accountId = 1001;
        string accountType = "Checking";
        decimal openingBalance = 2500.00m;

        // Act
        var account = new BankAccount
        (
            accountId,
            accountType,
            openingBalance
        );

        // Assert
        Assert.Equal(accountId, account.AccountId);
        Assert.Equal(accountType, account.AccountType);
        Assert.Equal(openingBalance, account.Balance);
    }

    [Fact]
    public void Deposit_ValidAmount_IncreasesBalance()
    {
        // Arrange
        int accountId = 1001;
        string accountType = "Checking";
        decimal openingBalance = 2500.00m;
        decimal depositAmount = 500.00m;

        var account = new BankAccount
        (
            accountId,
            accountType,
            openingBalance
        );

        // Act
        account.Deposit(depositAmount);
        // decimal newAccountBalance = openingBalance + depositAmount;

        // Assert
        Assert.Equal
        (
            openingBalance + depositAmount, 
            account.Balance
        );
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-500)]
    public void Deposit_InvalidAmount_ThrowsArgumentException(int depositAmount)
    {
        // Arrange
        int accountId = 1001;
        string accountType = "Checking";
        decimal openingBalance = 2500.00m;

        var account = new BankAccount
        (
            accountId,
            accountType,
            openingBalance
        );

        // Act & Assert
        Assert.Throws<ArgumentException>
        (
            () => account.Deposit(depositAmount)
        );
        Assert.Equal(openingBalance, account.Balance);

    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-1001)]
    public void Constructor_InvalidAccountId_ThrowsArgumentException(int accountId)
    {
        // Arrange
        string accountType = "Checking";
        decimal openingBalance = 2500.00m;

        // Act & Assert
        Assert.Throws<ArgumentException>
        (   () => 
            new BankAccount
            (
                accountId,
                accountType,
                openingBalance
            )
        );
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("  ")]
    [InlineData(null)]
    public void Constructor_InvalidAccountType_ThrowsArgumentException(string? accountType)
    {
        // Arrange
        int accountId = 1001;
        decimal openingBalance = 2500.00m;

        // Act & Assert
        Assert.Throws<ArgumentException>
        (   () => 
            new BankAccount
            (
                accountId,
                accountType!,
                openingBalance
            )
        );
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-500)]
    [InlineData(-2500)]
    public void Constructor_NegativeOpeningBalance_ThrowsArgumentException(int openingBalance)
    {
        // Arrange
        int accountId = 1001;
        string accountType = "Checking";

        // Act & Assert
        Assert.Throws<ArgumentException>
        (   () => 
            new BankAccount
            (
                accountId,
                accountType,
                openingBalance
            )
        );
    }

    [Fact]
    public void Constructor_NoOpeningValue_DefaultsToZero()
    {
        // Arrange
        int accountId = 1001;
        string accountType = "Checking";

        // Act
        var account = new BankAccount
        (
            accountId,
            accountType
        );

        // Assert
        Assert.Equal(0.00m, account.Balance);
    }
}
