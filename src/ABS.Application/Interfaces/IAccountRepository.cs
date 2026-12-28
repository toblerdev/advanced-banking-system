using ABS.Domain.Entities;

namespace ABS.Application.Interfaces;

public interface IAccountRepository
{
    Task<IReadOnlyList<BankAccount>> GetAllAccountsAsync(
        CancellationToken cancellationToken = default);

    Task<BankAccount?> GetAccountByIdAsync(
        long accountId,
        CancellationToken cancellationToken = default);

    Task<decimal> GetTotalBalanceByAccountTypeAsync(
        string accountType,
        CancellationToken cancellationToken = default);
}
