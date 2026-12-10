using ABS.Domain.Entities;
using ABS.Application.Interfaces;

namespace ABS.Application.Services;

public class AccountsService(IAccountRepository accountRepository)
{
    private readonly IAccountRepository _accountRepository = accountRepository;

    public IReadOnlyList<BankAccount> GetAllAccounts()
    {
        return _accountRepository.GetAllAccounts();
    }

    public BankAccount? GetAccountById(long accountId)
    {
        return _accountRepository.GetAccountById(accountId);
    }

    public decimal GetTotalBalanceByAccountType(string accountType)
    {
        if (string.IsNullOrWhiteSpace(accountType))
        {
            throw new ArgumentException("Account type must be provided.");
        }

        return _accountRepository.GetTotalBalanceByAccountType(accountType);

    }

}
