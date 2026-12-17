using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.Domain.Validation;

namespace ABS.Domain.ValueObjects;

public sealed class AccountRestrictionSnapshot
{
    public long AccountId { get; }

    public DateTimeOffset EffectiveAt { get; }

    public bool IsComplete { get; }

    public bool IsVerified { get; }

    public IReadOnlyList<AccountRestriction> Restrictions { get; }

    public IReadOnlyList<RestrictionType> RestrictionTypes { get; }

    public AccountRestrictionSnapshot(
        long accountId,
        DateTimeOffset effectiveAt,
        IEnumerable<AccountRestriction> restrictions,
        IEnumerable<RestrictionType> restrictionTypes,
        bool isComplete,
        bool isVerified)
    {
        if (accountId <=
            BankAccountConstants.UnassignedAccountId)
        {
            throw new ArgumentOutOfRangeException(
                nameof(accountId),
                "Account identity must be greater than zero.");
        }

        ArgumentNullException.ThrowIfNull(restrictions);

        ArgumentNullException.ThrowIfNull(restrictionTypes);

        DateTimeOffset utcEffectiveAt =
            AccountRestrictionValidator.NormalizeRequiredTimestamp(
                effectiveAt,
                nameof(effectiveAt));

        AccountRestriction[] restrictionItems =
            restrictions.ToArray();

        RestrictionType[] restrictionTypeItems =
            restrictionTypes.ToArray();

        AccountId = accountId;
        EffectiveAt = utcEffectiveAt;
        IsComplete = isComplete;
        IsVerified = isVerified;

        Restrictions =
            Array.AsReadOnly(restrictionItems);

        RestrictionTypes =
            Array.AsReadOnly(restrictionTypeItems);
    }
}
