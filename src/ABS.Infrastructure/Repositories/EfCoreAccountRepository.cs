using ABS.Application.Models;
using ABS.Infrastructure.Security;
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
    BankingDbContext dbContext) : IAccountRepository, ILinkedAccountRepository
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

    public async Task<IReadOnlyList<LinkedAccountResult>> GetLinkedAccountsAsync(
        long customerId, string customerNumber, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(customerId);
        var fixtures = PreviewFixtures.Accounts.Where(a =>
            a.PrimaryOwnerCustomerNumber == customerNumber ||
            a.JointOwnerCustomerNumber == customerNumber).ToDictionary(a => a.AccountNumber);
        if (fixtures.Count == 0)
            return [];

        var numbers = fixtures.Keys.ToArray();
        var now = DateTimeOffset.UtcNow;
        var rows = await (
            from account in AccountQuery()
            join link in _dbContext.CustomerAccounts on account.AccountId equals link.AccountId
            join role in _dbContext.RelationshipRoles on link.RelationshipRoleId equals role.RelationshipRoleId
            join customer in _dbContext.Customers on link.CustomerId equals customer.CustomerId
            where customer.CustomerId == customerId && customer.CustomerNumber == customerNumber
                && numbers.Contains(account.AccountNumber)
                && link.EffectiveFrom <= now && role.EffectiveFrom <= now && role.CanViewBalance
                && _dbContext.SyntheticDataAuthorizations.Any(auth =>
                    auth.DatasetCode == PreviewFixtures.DatasetCode &&
                    auth.IsAuthorized && auth.AuthorizedBy != "")
            orderby account.AccountNumber
            select new { Account = account, role.RoleCode, role.IsPrimaryOwner, role.IsJointOwner })
            .Take(numbers.Length)
            .ToListAsync(cancellationToken);

        var results = new List<LinkedAccountResult>();
        foreach (var row in rows)
        {
            var fixture = fixtures[row.Account.AccountNumber];
            bool primary = fixture.PrimaryOwnerCustomerNumber == customerNumber;
            var expectedRole = primary ? PreviewFixtures.PrimaryOwnerRoleCode : PreviewFixtures.JointOwnerRoleCode;
            if (row.RoleCode != expectedRole || row.IsPrimaryOwner != primary ||
                row.IsJointOwner == primary || row.Account.Product?.ProductCode.TrimEnd() != fixture.ProductCode)
                continue;

            results.Add(new LinkedAccountResult(
                AccountInquiryResult.FromDomain(AccountMapper.ToDomain(row.Account)),
                row.RoleCode, row.IsPrimaryOwner, row.IsJointOwner));
        }
        return results;
    }

    private IQueryable<AccountRecord> AccountQuery()
    {
        return _dbContext.Accounts
            .AsNoTracking()
            .Include(account => account.Product)
                .ThenInclude(product => product!.Currency);
    }
}
