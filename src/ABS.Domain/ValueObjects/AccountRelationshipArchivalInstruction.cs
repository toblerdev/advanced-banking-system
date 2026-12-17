namespace ABS.Domain.ValueObjects;

public sealed class AccountRelationshipArchivalInstruction
{
    public long CustomerId { get; }

    public long AccountId { get; }

    public long RelationshipRoleId { get; }

    public DateTimeOffset EffectiveFrom { get; }

    public DateTimeOffset EffectiveTo { get; }

    internal AccountRelationshipArchivalInstruction(
        long customerId,
        long accountId,
        long relationshipRoleId,
        DateTimeOffset effectiveFrom,
        DateTimeOffset effectiveTo)
    {
        if (customerId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(customerId),
                "Customer identity must be greater than zero.");
        }

        if (accountId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(accountId),
                "Account identity must be greater than zero.");
        }

        if (relationshipRoleId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(relationshipRoleId),
                "Relationship role identity must be greater than zero.");
        }

        DateTimeOffset utcEffectiveFrom =
            effectiveFrom.ToUniversalTime();

        DateTimeOffset utcEffectiveTo =
            effectiveTo.ToUniversalTime();

        if (utcEffectiveFrom == DateTimeOffset.MinValue)
        {
            throw new ArgumentOutOfRangeException(
                nameof(effectiveFrom),
                "Relationship effective timestamp must be valid.");
        }

        if (utcEffectiveTo == DateTimeOffset.MinValue ||
            utcEffectiveTo <= utcEffectiveFrom)
        {
            throw new ArgumentOutOfRangeException(
                nameof(effectiveTo),
                "Relationship termination must occur after its effective start.");
        }

        CustomerId = customerId;

        AccountId = accountId;

        RelationshipRoleId = relationshipRoleId;

        EffectiveFrom = utcEffectiveFrom;

        EffectiveTo = utcEffectiveTo;
    }
}
