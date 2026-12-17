using ABS.Domain.Entities;

namespace ABS.Domain.ValueObjects;

public sealed class AccountLifecycleRelationshipSnapshot
{
    public long AccountId { get; }

    public IReadOnlyCollection<CustomerAccount> Relationships
    {
        get;
    }

    public bool IsComplete { get; }

    public bool IsVerified { get; }

    public AccountLifecycleRelationshipSnapshot(
        long accountId,
        IReadOnlyCollection<CustomerAccount> relationships,
        bool isComplete,
        bool isVerified)
    {
        if (accountId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(accountId),
                "Account identity must be greater than zero.");
        }

        ArgumentNullException.ThrowIfNull(relationships);

        CustomerAccount[] relationshipItems =
            relationships.ToArray();

        if (relationshipItems.Any(item => item is null))
        {
            throw new ArgumentException(
                "Relationship collection cannot contain null entries.",
                nameof(relationships));
        }

        if (relationshipItems.Any(item =>
            item.CustomerId <= 0 ||
            item.AccountId <= 0 ||
            item.RelationshipRoleId <= 0))
        {
            throw new ArgumentException(
                "Relationship identifiers must be positive.",
                nameof(relationships));
        }

        if (relationshipItems.Any(item =>
            item.AccountId != accountId))
        {
            throw new ArgumentException(
                "All relationships must belong to the specified account.",
                nameof(relationships));
        }

        if (relationshipItems
            .GroupBy(item => item.CustomerId)
            .Any(group => group.Count() > 1))
        {
            throw new ArgumentException(
                "Duplicate customer-account relationships are not permitted.",
                nameof(relationships));
        }

        if (relationshipItems.Any(item =>
            item.EffectiveFrom == DateTimeOffset.MinValue ||
            item.EffectiveFrom.Offset != TimeSpan.Zero))
        {
            throw new ArgumentException(
                "Relationship effective timestamps must be valid UTC timestamps.",
                nameof(relationships));
        }

        AccountId = accountId;

        Relationships =
            Array.AsReadOnly(relationshipItems);

        IsComplete = isComplete;

        IsVerified = isVerified;
    }
}
