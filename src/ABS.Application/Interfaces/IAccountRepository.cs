using ABS.Domain.Entities;

namespace ABS.Application.Interfaces;

public interface IAccountRepository
{
    IReadOnlyList<BankAccount> GetAllAccounts();

    BankAccount? GetAccountById(long accountId);

    decimal GetTotalBalanceByAccountType(string accountType);
}
