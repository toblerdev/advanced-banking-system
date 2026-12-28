using ABS.Application.Interfaces;
using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.Services;

namespace ABS.Infrastructure.Repositories;

public class InMemoryAccountRepository : IAccountRepository
{
    private readonly List<BankAccount> _accounts = new();

    private readonly Currency _aggregationCurrency;

    public InMemoryAccountRepository()
    {
        DateTimeOffset timestamp =
            new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        // The initial ABS release supports USD aggregation only.
        // Use an explicit currency even when no accounts match.
        _aggregationCurrency = Currency.CreateUsd(timestamp);

        AccountProduct checkingProduct = CreateSeedProduct(
            accountProductId: 101L,
            accountTypeId: AccountTypeConstants.CheckingId,
            productCode: "BASIC_CHECKING",
            description: "Basic Checking",
            timestamp: timestamp);

        AccountProduct savingsProduct = CreateSeedProduct(
            accountProductId: 102L,
            accountTypeId: AccountTypeConstants.SavingsId,
            productCode: "BASIC_SAVINGS",
            description: "Basic Savings",
            timestamp: timestamp);

        _accounts.Add(
            BankAccount.Reconstitute(
                accountId: 1001L,
                accountNumber: "0000010001",
                product: checkingProduct,
                status: AccountStatus.Open,
                balance: 2500.00m,
                statusEffectiveFrom: timestamp,
                productEffectiveFrom: timestamp,
                createdAt: timestamp,
                updatedAt: timestamp));

        _accounts.Add(
            BankAccount.Reconstitute(
                accountId: 1002L,
                accountNumber: "0000010002",
                product: savingsProduct,
                status: AccountStatus.Open,
                balance: 5000.00m,
                statusEffectiveFrom: timestamp,
                productEffectiveFrom: timestamp,
                createdAt: timestamp,
                updatedAt: timestamp));
    }

    public Task<IReadOnlyList<BankAccount>> GetAllAccountsAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<IReadOnlyList<BankAccount>>(
            _accounts.AsReadOnly());
    }

    public Task<BankAccount?> GetAccountByIdAsync(
        long accountId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(
            _accounts.FirstOrDefault(
                account => account.AccountId == accountId));
    }

    public Task<decimal> GetTotalBalanceByAccountTypeAsync(
        string accountType,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var balances = _accounts
            .Where(account => account.AccountType == accountType)
            .Select(account => account.CurrentBalance);

        // Aggregate exact monetary values in an explicit currency.
        // Incompatible currencies must never be combined.
        var total = MonetaryAggregation.Sum(
            balances,
            _aggregationCurrency);

        // Preserve the existing repository contract until ABS-103.
        // Conversion must be exact or fail explicitly.
        return Task.FromResult(total.ToDecimal());
    }

    private static AccountProduct CreateSeedProduct(
        long accountProductId,
        long accountTypeId,
        string productCode,
        string description,
        DateTimeOffset timestamp)
    {
        return AccountProduct.Reconstitute(
            accountProductId: accountProductId,
            accountTypeId: accountTypeId,
            productCode: productCode,
            description: description,
            currencyCode:
                AccountProductConstants.SupportedCurrencyCode,
            effectiveFrom: timestamp,
            createdAt: timestamp,
            updatedAt: timestamp,
            maxJointOwners: null,
            maxCoBorrowers: null,
            dormancyEnabled: null,
            dormancyThresholdDays: null,
            allowDormantDeposits: null,
            requireDormancyReactivation: null,
            minimumOpeningDeposit: 0.00m,
            minimumBalance: 0.00m,
            allowOverdraft: false,
            allowIndividualCustomers: true,
            allowOrganizationCustomers: false,
            isAssignable: true);
    }
}
