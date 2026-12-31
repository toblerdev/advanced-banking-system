using ABS.Domain.Entities;

namespace ABS.Application.Models;

/// <summary>
/// Display fields for one persisted account after customer and account scope checks.
/// AccountNumber is a business identifier and retains leading zeros.
/// </summary>
public sealed record AccountInquiryResult(
    long AccountId,
    string AccountNumber,
    string ProductCode,
    string AccountType,
    string AccountStatusCode,
    string CurrentBalance,
    string CurrencyCode)
{
    public static AccountInquiryResult FromDomain(BankAccount account)
    {
        ArgumentNullException.ThrowIfNull(account);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(account.AccountId);

        return new AccountInquiryResult(
            account.AccountId,
            account.AccountNumber,
            account.Product.ProductCode,
            account.AccountType,
            account.Status.AccountStatusCode,
            MoneyFormatter.Format(account.CurrentBalance),
            account.CurrencyCode);
    }
}
