using ABS.Domain.Constants;
using ABS.Domain.Validation;

namespace ABS.Domain.Entities;

public sealed class RestrictionType
{
    // Identity and description

    public long RestrictionTypeId { get; private set; }

    public string RestrictionCode { get; private set; }

    public string Description { get; private set; }

    // Operation blocking flags

    public bool BlockDeposits { get; private set; }

    public bool BlockWithdrawals { get; private set; }

    public bool BlockTransfersIn { get; private set; }

    public bool BlockTransfersOut { get; private set; }

    public bool BlockAccountClosure { get; private set; }

    public bool BlockOwnershipChanges { get; private set; }

    // Lifecycle and auditing

    public bool IsAssignable { get; private set; }

    public DateTimeOffset EffectiveFrom { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    private RestrictionType(
        long restrictionTypeId,
        string restrictionCode,
        string description,
        bool blockDeposits,
        bool blockWithdrawals,
        bool blockTransfersIn,
        bool blockTransfersOut,
        bool blockAccountClosure,
        bool blockOwnershipChanges,
        bool isAssignable,
        DateTimeOffset effectiveFrom,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt)
    {
        RestrictionTypeId = restrictionTypeId;
        RestrictionCode = restrictionCode;
        Description = description;

        BlockDeposits = blockDeposits;
        BlockWithdrawals = blockWithdrawals;
        BlockTransfersIn = blockTransfersIn;
        BlockTransfersOut = blockTransfersOut;
        BlockAccountClosure = blockAccountClosure;
        BlockOwnershipChanges = blockOwnershipChanges;

        IsAssignable = isAssignable;
        EffectiveFrom = effectiveFrom;
        CreatedAt = createdAt;
        UpdatedAt = updatedAt;
    }

    public static RestrictionType Create(
        string restrictionCode,
        string description,
        DateTimeOffset timestamp,
        bool blockDeposits,
        bool blockWithdrawals,
        bool blockTransfersIn,
        bool blockTransfersOut,
        bool blockAccountClosure,
        bool blockOwnershipChanges,
        bool isAssignable = true)
    {
        string normalizedRestrictionCode =
            IdentifierValidator.NormalizeRequired(
                restrictionCode,
                RestrictionTypeConstants.RestrictionCodeMaxLength,
                nameof(restrictionCode));

        string normalizedDescription =
            AccountRestrictionValidator.NormalizeSingleLineRequired(
                description,
                RestrictionTypeConstants.DescriptionMaxLength,
                nameof(description));

        AccountRestrictionValidator.ValidateBlockingFlags(
            blockDeposits,
            blockWithdrawals,
            blockTransfersIn,
            blockTransfersOut,
            blockAccountClosure,
            blockOwnershipChanges);

        DateTimeOffset utcTimestamp =
            AccountRestrictionValidator.NormalizeRequiredTimestamp(
                timestamp,
                nameof(timestamp));

        return new RestrictionType(
            RestrictionTypeConstants.UnassignedRestrictionTypeId,
            normalizedRestrictionCode,
            normalizedDescription,
            blockDeposits,
            blockWithdrawals,
            blockTransfersIn,
            blockTransfersOut,
            blockAccountClosure,
            blockOwnershipChanges,
            isAssignable,
            utcTimestamp,
            utcTimestamp,
            utcTimestamp);
    }

    public static RestrictionType Reconstitute(
        long restrictionTypeId,
        string restrictionCode,
        string description,
        DateTimeOffset effectiveFrom,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt,
        bool blockDeposits,
        bool blockWithdrawals,
        bool blockTransfersIn,
        bool blockTransfersOut,
        bool blockAccountClosure,
        bool blockOwnershipChanges,
        bool isAssignable)
    {
        if (restrictionTypeId <=
            RestrictionTypeConstants.UnassignedRestrictionTypeId)
        {
            throw new ArgumentOutOfRangeException(
                nameof(restrictionTypeId),
                "An existing restriction type must have a positive ID.");
        }

        string validatedRestrictionCode =
            IdentifierValidator.ValidateCanonicalRequired(
                restrictionCode,
                RestrictionTypeConstants.RestrictionCodeMaxLength,
                nameof(restrictionCode));

        string validatedDescription =
            AccountRestrictionValidator.ValidateCanonicalSingleLineRequired(
                description,
                RestrictionTypeConstants.DescriptionMaxLength,
                nameof(description));

        AccountRestrictionValidator.ValidateBlockingFlags(
            blockDeposits,
            blockWithdrawals,
            blockTransfersIn,
            blockTransfersOut,
            blockAccountClosure,
            blockOwnershipChanges);

        DateTimeOffset utcEffectiveFrom =
            AccountRestrictionValidator.NormalizeRequiredTimestamp(
                effectiveFrom,
                nameof(effectiveFrom));

        DateTimeOffset utcCreatedAt =
            AccountRestrictionValidator.NormalizeRequiredTimestamp(
                createdAt,
                nameof(createdAt));

        DateTimeOffset utcUpdatedAt =
            AccountRestrictionValidator.NormalizeRequiredTimestamp(
                updatedAt,
                nameof(updatedAt));

        if (utcUpdatedAt < utcCreatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(updatedAt),
                "UpdatedAt cannot precede CreatedAt.");
        }

        if (utcEffectiveFrom < utcCreatedAt ||
            utcEffectiveFrom > utcUpdatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(effectiveFrom),
                "EffectiveFrom must fall within the restriction type lifecycle.");
        }

        return new RestrictionType(
            restrictionTypeId,
            validatedRestrictionCode,
            validatedDescription,
            blockDeposits,
            blockWithdrawals,
            blockTransfersIn,
            blockTransfersOut,
            blockAccountClosure,
            blockOwnershipChanges,
            isAssignable,
            utcEffectiveFrom,
            utcCreatedAt,
            utcUpdatedAt);
    }
}
