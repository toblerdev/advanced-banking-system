using ABS.Domain.Constants;
using ABS.Domain.Validation;
using ABS.Domain.ValueObjects;

namespace ABS.Domain.Entities;

public sealed class AccountRestriction
{
    // Identity and associations

    public long AccountRestrictionId { get; private set; }

    public long AccountId { get; private set; }

    public long RestrictionTypeId { get; private set; }

    // Effective assignment

    public DateTimeOffset EffectiveFrom { get; private set; }

    public string Reason { get; private set; }

    private AccountRestriction(
        long accountRestrictionId,
        long accountId,
        long restrictionTypeId,
        DateTimeOffset effectiveFrom,
        string reason)
    {
        AccountRestrictionId = accountRestrictionId;
        AccountId = accountId;
        RestrictionTypeId = restrictionTypeId;
        EffectiveFrom = effectiveFrom;
        Reason = reason;
    }

    public static AccountRestriction Create(
        BankAccount account,
        RestrictionType restrictionType,
        string reason,
        AccountRestrictionChangeContext changeContext)
    {
        ArgumentNullException.ThrowIfNull(account);

        ArgumentNullException.ThrowIfNull(restrictionType);

        ArgumentNullException.ThrowIfNull(changeContext);

        ValidateAssignment(
            account,
            restrictionType,
            changeContext);

        string normalizedReason =
            AccountRestrictionValidator.NormalizeSingleLineRequired(
                reason,
                AccountRestrictionConstants.ReasonMaxLength,
                nameof(reason));

        return new AccountRestriction(
            AccountRestrictionConstants.UnassignedAccountRestrictionId,
            account.AccountId,
            restrictionType.RestrictionTypeId,
            changeContext.EffectiveAt,
            normalizedReason);
    }

    public static AccountRestriction Reconstitute(
        long accountRestrictionId,
        long accountId,
        long restrictionTypeId,
        DateTimeOffset effectiveFrom,
        string reason)
    {
        if (accountRestrictionId <=
            AccountRestrictionConstants.UnassignedAccountRestrictionId)
        {
            throw new ArgumentOutOfRangeException(
                nameof(accountRestrictionId),
                "An existing restriction must have a positive ID.");
        }

        if (accountId <= BankAccountConstants.UnassignedAccountId)
        {
            throw new ArgumentOutOfRangeException(
                nameof(accountId),
                "Account identity must be greater than zero.");
        }

        if (restrictionTypeId <=
            RestrictionTypeConstants.UnassignedRestrictionTypeId)
        {
            throw new ArgumentOutOfRangeException(
                nameof(restrictionTypeId),
                "Restriction type identity must be greater than zero.");
        }

        DateTimeOffset utcEffectiveFrom =
            AccountRestrictionValidator.NormalizeRequiredTimestamp(
                effectiveFrom,
                nameof(effectiveFrom));

        string validatedReason =
            AccountRestrictionValidator.ValidateCanonicalSingleLineRequired(
                reason,
                AccountRestrictionConstants.ReasonMaxLength,
                nameof(reason));

        return new AccountRestriction(
            accountRestrictionId,
            accountId,
            restrictionTypeId,
            utcEffectiveFrom,
            validatedReason);
    }

    private static void ValidateAssignment(
        BankAccount account,
        RestrictionType restrictionType,
        AccountRestrictionChangeContext changeContext)
    {
        if (account.AccountId <=
            BankAccountConstants.UnassignedAccountId)
        {
            throw new ArgumentException(
                "Restriction assignment requires a persisted account.",
                nameof(account));
        }

        if (restrictionType.RestrictionTypeId <=
            RestrictionTypeConstants.UnassignedRestrictionTypeId)
        {
            throw new ArgumentException(
                "Restriction assignment requires a persisted restriction type.",
                nameof(restrictionType));
        }

        if (account.AccountTypeId is not
            (AccountTypeConstants.CheckingId or
             AccountTypeConstants.SavingsId))
        {
            throw new InvalidOperationException(
                "Restrictions are not supported for this account type.");
        }

        if (account.AccountStatusId is not
            (AccountStatusConstants.PendingId or
             AccountStatusConstants.OpenId or
             AccountStatusConstants.DormantId))
        {
            throw new InvalidOperationException(
                "Restrictions cannot be assigned in the current account status.");
        }

        if (!restrictionType.IsAssignable)
        {
            throw new InvalidOperationException(
                "The restriction type is not assignable.");
        }

        if (restrictionType.EffectiveFrom >
            changeContext.EffectiveAt)
        {
            throw new ArgumentException(
                "The restriction type is not yet effective.",
                nameof(changeContext));
        }

        if (changeContext.EffectiveAt < account.CreatedAt ||
            changeContext.EffectiveAt < account.UpdatedAt)
        {
            throw new ArgumentException(
                "Restriction assignment cannot precede the current account state.",
                nameof(changeContext));
        }
    }
}
