using ABS.Application.Interfaces;
using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.Services;
using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Persistence.Mappers;
using ABS.Infrastructure.Persistence.Models.Account;
using Microsoft.EntityFrameworkCore;

namespace ABS.Infrastructure.Repositories;

/// <summary>
/// Read-only PostgreSQL-backed account repository.
/// Financial writes require separate authorization and transaction controls.
/// </summary>
public sealed class EfCoreAccountRepository(
    BankingDbContext dbContext) : IAccountRepository
{
    private readonly BankingDbContext _dbContext = dbContext;

    public async Task<IReadOnlyList<BankAccount>> GetAllAccountsAsync(
        CancellationToken cancellationToken = default)
    {
        var records = await AccountQuery()
            .OrderBy(account => account.AccountId)
            .ToListAsync(cancellationToken);

        return records
            .Select(AccountMapper.ToDomain)
            .ToList();
    }

    public async Task<BankAccount?> GetAccountByIdAsync(
        long accountId,
        CancellationToken cancellationToken = default)
    {
        var record = await AccountQuery()
            .SingleOrDefaultAsync(
                account => account.AccountId == accountId,
                cancellationToken);

        return record is null
            ? null
            : AccountMapper.ToDomain(record);
    }

    public async Task<decimal> GetTotalBalanceByAccountTypeAsync(
        string accountType,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(accountType);

        long? accountTypeId = accountType switch
        {
            "Checking" => AccountTypeConstants.CheckingId,
            "Savings" => AccountTypeConstants.SavingsId,
            _ => null
        };

        if (accountTypeId is null)
        {
            return 0.00m;
        }

        var records = await AccountQuery()
            .Where(account =>
                account.Product!.AccountTypeId == accountTypeId.Value)
            .ToListAsync(cancellationToken);

        var accounts = records
            .Select(AccountMapper.ToDomain)
            .ToList();

        if (accounts.Count == 0)
        {
            return 0.00m;
        }

        var currency = accounts[0].Currency;

        return MonetaryAggregation.Sum(
            accounts.Select(account => account.CurrentBalance),
            currency).ToDecimal();
    }

    private IQueryable<AccountRecord> AccountQuery()
    {
        return _dbContext.Accounts
            .AsNoTracking()
            .Include(account => account.Product)
                .ThenInclude(product => product!.Currency);
    }
}
