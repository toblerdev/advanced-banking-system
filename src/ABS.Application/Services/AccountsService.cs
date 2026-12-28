using ABS.Domain.Entities;
using ABS.Application.Interfaces;

namespace ABS.Application.Services;

public class AccountsService(IAccountRepository accountRepository)
{
    private readonly IAccountRepository _accountRepository = accountRepository;

    public Task<IReadOnlyList<BankAccount>> GetAllAccountsAsync(
        CancellationToken cancellationToken = default)
    {
        return _accountRepository.GetAllAccountsAsync(cancellationToken);
    }

    public Task<BankAccount?> GetAccountByIdAsync(
        long accountId,
        CancellationToken cancellationToken = default)
    {
        return _accountRepository.GetAccountByIdAsync(
            accountId,
            cancellationToken);
    }

    public Task<decimal> GetTotalBalanceByAccountTypeAsync(
        string accountType,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(accountType))
        {
            throw new ArgumentException(
                "Account type must be provided.",
                nameof(accountType));
        }

        return _accountRepository.GetTotalBalanceByAccountTypeAsync(
            accountType,
            cancellationToken);
    }
}
