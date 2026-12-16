using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.Enums;
using ABS.Domain.ValueObjects;

namespace ABS.Domain.Services;

public static class ProductReassignmentOwnershipEvaluator
{
    public static AccountOwnershipValidationResult Evaluate(
        BankAccount account,
        AccountProduct destinationProduct,
        IReadOnlyCollection<CustomerAccount> relationships,
        IReadOnlyCollection<RelationshipRole> relationshipRoles,
        BankConfiguration bankConfiguration,
        DateTimeOffset effectiveAt)
    {
        ArgumentNullException.ThrowIfNull(destinationProduct);

        AccountOwnershipSnapshot snapshot =
            AccountOwnershipSnapshot.Create(
                account,
                relationships,
                relationshipRoles,
                effectiveAt,
                nameof(relationships));

        EffectiveProductConfiguration destinationConfiguration =
            EffectiveProductConfigurationResolver.Resolve(
                destinationProduct,
                bankConfiguration,
                effectiveAt);

        if (!AccountOwnershipValidator.IsDepositAccount(account))
        {
            return AccountOwnershipValidationResult
                .UnsupportedAccountType;
        }

        if (destinationProduct.AccountTypeId !=
                AccountTypeConstants.CheckingId &&
            destinationProduct.AccountTypeId !=
                AccountTypeConstants.SavingsId)
        {
            return AccountOwnershipValidationResult
                .UnsupportedAccountType;
        }

        if (account.AccountStatusId !=
            AccountStatusConstants.OpenId)
        {
            return AccountOwnershipValidationResult
                .UnsupportedAccountStatus;
        }

        return AccountOwnershipValidator.ValidateArrangement(
            account,
            snapshot,
            AccountStatusConstants.OpenId,
            destinationConfiguration.MaxJointOwners,
            grandfatheringEstablished: false);
    }
}
