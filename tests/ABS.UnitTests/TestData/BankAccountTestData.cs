using ABS.Domain.Constants;
using ABS.Domain.Entities;

namespace ABS.UnitTests.TestData;

internal static class BankAccountTestData
{
    internal static readonly DateTimeOffset ProductCreatedAt =
        new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    internal static readonly DateTimeOffset AccountCreatedAt =
        new(2026, 2, 1, 0, 0, 0, TimeSpan.Zero);

    internal const long DefaultAccountId = 1001L;

    internal const string DefaultAccountNumber =
        "0000010001";

    internal static AccountProduct CreateProduct(
        long accountTypeId = AccountTypeConstants.CheckingId,
        bool isAssignable = true,
        DateTimeOffset? effectiveFrom = null)
    {
        bool isSavings =
            accountTypeId == AccountTypeConstants.SavingsId;

        return AccountProduct.Reconstitute(
            accountProductId: isSavings ? 102L : 101L,
            accountTypeId: accountTypeId,
            productCode: isSavings
                ? "BASIC_SAVINGS"
                : "BASIC_CHECKING",
            description: isSavings
                ? "Basic Savings"
                : "Basic Checking",
            currencyCode:
                AccountProductConstants.SupportedCurrencyCode,
            effectiveFrom:
                effectiveFrom ?? ProductCreatedAt,
            createdAt: ProductCreatedAt,
            updatedAt: ProductCreatedAt,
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
            isAssignable: isAssignable);
    }

    internal static BankAccount RestoreAccount(
        long accountId = DefaultAccountId,
        string accountNumber = DefaultAccountNumber,
        AccountProduct? product = null,
        AccountStatus? status = null,
        decimal balance = 2500.00m,
        DateTimeOffset? statusEffectiveFrom = null,
        DateTimeOffset? productEffectiveFrom = null,
        DateTimeOffset? createdAt = null,
        DateTimeOffset? updatedAt = null)
    {
        DateTimeOffset creationTimestamp =
            createdAt ?? AccountCreatedAt;

        return BankAccount.Reconstitute(
            accountId: accountId,
            accountNumber: accountNumber,
            product: product ?? CreateProduct(),
            status: status ?? AccountStatus.Open,
            balance: balance,
            statusEffectiveFrom:
                statusEffectiveFrom ?? creationTimestamp,
            productEffectiveFrom:
                productEffectiveFrom ?? creationTimestamp,
            createdAt: creationTimestamp,
            updatedAt: updatedAt ?? creationTimestamp);
    }
}
