using ABS.Domain.Entities;

namespace ABS.Application.Interfaces;

public interface IAccountRepository
{
    IReadOnlyList<BankAccount> GetAllAccounts();

    BankAccount? GetAccountById(int accountId);

    decimal GetTotalBalanceByAccountType(string accountType);

}