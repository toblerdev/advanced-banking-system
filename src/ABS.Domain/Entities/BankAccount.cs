namespace ABS.Domain.Entities;

public class BankAccount
{
    public int AccountId { get; private set; }
    public string AccountType { get; private set; } = string.Empty;
    public decimal Balance { get; private set; }

    public BankAccount(
        int accountId,
        string accountType,
        decimal openingBalance = 0.00m)
    {
        if (accountId <=0)
        {
            throw new ArgumentException("Account ID must be greater than zero.");
        }
        if (string.IsNullOrWhiteSpace(accountType))
        {
            throw new ArgumentException("Account type must be provided.");
        }
        if (openingBalance < 0)
        {
            throw new ArgumentException("Opening balance cannot be negative.");
        }

        AccountId = accountId;
        AccountType = accountType;
        Balance = openingBalance;
    }

    public void Deposit(decimal amount)
    {
        if (amount <= 0)
        {
            throw new ArgumentException("Deposit amount must be greater than zero.");
        }
    
        Balance += amount;

    }

}
