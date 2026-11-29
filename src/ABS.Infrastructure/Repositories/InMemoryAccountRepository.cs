using ABS.Application.Interfaces;
using ABS.Domain.Entities;

namespace ABS.Infrastructure.Repositories;

public class InMemoryAccountRepository : IAccountRepository
{
    private readonly List<BankAccount> _accounts = new();

    public InMemoryAccountRepository()
    {
        _accounts.Add
        (
            new BankAccount(1001, "Checking", 2500.00m)
        );
        _accounts.Add
        (
            new BankAccount(1002, "Savings", 5000.00m)
        );
    }

    public IReadOnlyList<BankAccount> GetAllAccounts()
    {
        return _accounts.AsReadOnly();
    }

    public BankAccount? GetAccountById(int accountId)
    {
        return _accounts.FirstOrDefault
        (
            acccount => acccount.AccountId == accountId
        );
    }

    public decimal GetTotalBalanceByAccountType(string accountType)
    {
        return _accounts
            .Where(account => account.AccountType == accountType)
            .Sum(account => account.Balance);
    }
}
