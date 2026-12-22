using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Infrastructure.Persistence.Models.Account;

namespace ABS.Infrastructure.Persistence.Mappers;

public static class AccountMapper
{
    public static BankAccount ToDomain(AccountRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        if (record.Product is null)
        {
            throw new InvalidOperationException(
                "Account product reference was not loaded.");
        }

        if (record.AccountProductId != record.Product.AccountProductId)
        {
            throw new InvalidOperationException(
                "Account product identity does not match its reference.");
        }

        if (record.CurrencyId != record.Product.CurrencyId)
        {
            throw new InvalidOperationException(
                "Account currency identity does not match its product.");
        }

        AccountProduct product =
            AccountProductMapper.ToDomain(record.Product);

        AccountStatus status = ResolveStatus(record.AccountStatusId);

        return BankAccount.Reconstitute(
            record.AccountId,
            record.AccountNumber,
            product,
            status,
            record.CurrentBalance,
            record.StatusEffectiveFrom,
            record.ProductEffectiveFrom,
            record.CreatedAt,
            record.UpdatedAt);
    }

    public static AccountRecord ToRecord(BankAccount account)
    {
        ArgumentNullException.ThrowIfNull(account);

        return new AccountRecord
        {
            AccountId = account.AccountId,
            AccountNumber = account.AccountNumber,
            AccountProductId = account.AccountProductId,
            AccountStatusId = account.AccountStatusId,
            CurrencyId = account.CurrencyId,
            CurrentBalance = account.CurrentBalance.Amount,
            StatusEffectiveFrom = account.StatusEffectiveFrom,
            ProductEffectiveFrom = account.ProductEffectiveFrom,
            CreatedAt = account.CreatedAt,
            UpdatedAt = account.UpdatedAt
        };
    }

    private static AccountStatus ResolveStatus(long statusId)
    {
        return statusId switch
        {
            AccountStatusConstants.PendingId => AccountStatus.Pending,
            AccountStatusConstants.OpenId => AccountStatus.Open,
            AccountStatusConstants.DormantId => AccountStatus.Dormant,
            AccountStatusConstants.ClosedId => AccountStatus.Closed,
            AccountStatusConstants.CancelledId => AccountStatus.Cancelled,

            _ => throw new InvalidOperationException(
                $"Unsupported persisted account status ID: {statusId}.")
        };
    }
}
