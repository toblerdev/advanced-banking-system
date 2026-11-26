using ABS.Api.Models;

namespace ABS.Api.Services;

public class AccountsService
{
    private readonly List<BankAccount> _accounts = new();

    public AccountsService()
    {
        _accounts.Add(new BankAccount(1001, "Checking", 2500.00m));
        _accounts.Add(new BankAccount(1002, "Savings", 5000.00m));
    }

    public List<BankAccount> GetAllAccounts()
    {
        return _accounts;
    }

    public BankAccount? GetAccountById(int accountId)
    {
        return _accounts.FirstOrDefault(
            account => account.AccountId == accountId);
    }

    public decimal GetTotalBalanceByAccountType(string accountType)
    {
        if (string.IsNullOrWhiteSpace(accountType))
        {
            throw new ArgumentException("Account type must be provided.");
        }

        var totalBalance = _accounts
            .Where(account => account.AccountType == accountType)
            .Sum(account => account.Balance);

        return totalBalance;       

    }

}

