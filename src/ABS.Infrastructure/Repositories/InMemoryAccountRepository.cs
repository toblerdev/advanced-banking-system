using ABS.Application.Interfaces;
using ABS.Domain.Constants;
using ABS.Domain.Entities;

namespace ABS.Infrastructure.Repositories;

public class InMemoryAccountRepository : IAccountRepository
{
    private readonly List<BankAccount> _accounts = new();

    public InMemoryAccountRepository()
    {
        DateTimeOffset timestamp =
            new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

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

    public IReadOnlyList<BankAccount> GetAllAccounts()
    {
        return _accounts.AsReadOnly();
    }

    public BankAccount? GetAccountById(long accountId)
    {
        return _accounts.FirstOrDefault(
            account => account.AccountId == accountId);
    }

    public decimal GetTotalBalanceByAccountType(
        string accountType)
    {
        return _accounts
            .Where(account => account.AccountType == accountType)
            .Sum(account => account.Balance);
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
