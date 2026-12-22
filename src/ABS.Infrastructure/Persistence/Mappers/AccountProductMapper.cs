using ABS.Domain.Entities;
using ABS.Infrastructure.Persistence.Models.Account;

namespace ABS.Infrastructure.Persistence.Mappers;

public static class AccountProductMapper
{
    public static AccountProduct ToDomain(AccountProductRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        if (record.Currency is null)
        {
            throw new InvalidOperationException(
                "Account product currency reference was not loaded.");
        }

        if (record.CurrencyId != record.Currency.CurrencyId)
        {
            throw new InvalidOperationException(
                "Account product currency identity does not match its reference.");
        }

        Currency currency = CurrencyMapper.ToDomain(record.Currency);

        return AccountProduct.Reconstitute(
            record.AccountProductId,
            record.AccountTypeId,
            record.ProductCode.TrimEnd(),
            record.Description,
            currency,
            record.EffectiveFrom,
            record.CreatedAt,
            record.UpdatedAt,
            record.MaxJointOwners,
            record.MaxCoBorrowers,
            record.DormancyEnabled,
            record.DormancyThresholdDays,
            record.AllowDormantDeposits,
            record.RequireDormancyReactivation,
            record.MinimumOpeningDeposit,
            record.MinimumBalance,
            record.AllowOverdraft,
            record.AllowIndividualCustomers,
            record.AllowOrganizationCustomers,
            record.IsAssignable);
    }

    public static AccountProductRecord ToRecord(AccountProduct product)
    {
        ArgumentNullException.ThrowIfNull(product);

        return new AccountProductRecord
        {
            AccountProductId = product.AccountProductId,
            AccountTypeId = product.AccountTypeId,
            ProductCode = product.ProductCode,
            Description = product.Description,
            CurrencyId = product.CurrencyId,
            MaxJointOwners = product.MaxJointOwners,
            MaxCoBorrowers = product.MaxCoBorrowers,
            DormancyEnabled = product.DormancyEnabled,
            DormancyThresholdDays = product.DormancyThresholdDays,
            AllowDormantDeposits = product.AllowDormantDeposits,
            RequireDormancyReactivation =
                product.RequireDormancyReactivation,
            MinimumOpeningDeposit =
                product.MinimumOpeningDepositAmount.Amount,
            MinimumBalance = product.MinimumBalanceAmount.Amount,
            AllowOverdraft = product.AllowOverdraft,
            AllowIndividualCustomers = product.AllowIndividualCustomers,
            AllowOrganizationCustomers = product.AllowOrganizationCustomers,
            IsAssignable = product.IsAssignable,
            EffectiveFrom = product.EffectiveFrom,
            CreatedAt = product.CreatedAt,
            UpdatedAt = product.UpdatedAt
        };
    }
}
