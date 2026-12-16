using ABS.Domain.Entities;

namespace ABS.Domain.Services;

internal sealed class AccountOwnershipSnapshot
{
    internal sealed record Entry(
        CustomerAccount Relationship,
        RelationshipRole Role);

    private readonly Dictionary<long, Entry> entries;

    internal DateTimeOffset EffectiveAt { get; }

    internal bool HasInvalidChronology { get; }

    internal int RelationshipCount => entries.Count;

    internal IEnumerable<Entry> Entries => entries.Values;

    internal int PrimaryOwnerCount =>
        Entries.Count(entry => entry.Role.IsPrimaryOwner);

    internal int JointOwnerCount =>
        Entries.Count(entry => entry.Role.IsJointOwner);

    internal bool HasBorrowerRole =>
        Entries.Any(entry =>
            entry.Role.IsPrimaryBorrower ||
            entry.Role.IsCoBorrower);

    internal long? PrimaryOwnerId =>
        PrimaryOwnerCount == 1
            ? Entries.Single(entry =>
                entry.Role.IsPrimaryOwner)
                .Relationship.CustomerId
            : null;

    internal IEnumerable<long> JointOwnerIds =>
        Entries
            .Where(entry => entry.Role.IsJointOwner)
            .Select(entry => entry.Relationship.CustomerId);

    internal IEnumerable<long> OwnerIds =>
        Entries
            .Where(entry =>
                entry.Role.IsPrimaryOwner ||
                entry.Role.IsJointOwner)
            .Select(entry => entry.Relationship.CustomerId);

    private AccountOwnershipSnapshot(
        Dictionary<long, Entry> entries,
        DateTimeOffset effectiveAt,
        bool hasInvalidChronology)
    {
        this.entries = entries;
        EffectiveAt = effectiveAt;
        HasInvalidChronology = hasInvalidChronology;
    }

    internal Entry? Find(long customerId)
    {
        return entries.GetValueOrDefault(customerId);
    }

    internal static AccountOwnershipSnapshot Create(
        BankAccount account,
        IReadOnlyCollection<CustomerAccount> relationships,
        IReadOnlyCollection<RelationshipRole> relationshipRoles,
        DateTimeOffset effectiveAt,
        string relationshipParameterName)
    {
        ArgumentNullException.ThrowIfNull(account);

        ArgumentNullException.ThrowIfNull(
            relationships,
            relationshipParameterName);

        ArgumentNullException.ThrowIfNull(
            relationshipRoles);

        if (account.AccountId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(account),
                "A positive persistent account ID is required.");
        }

        DateTimeOffset utcEffectiveAt =
            effectiveAt.ToUniversalTime();

        if (utcEffectiveAt == DateTimeOffset.MinValue)
        {
            throw new ArgumentOutOfRangeException(
                nameof(effectiveAt),
                "Evaluation timestamp must be valid.");
        }

        CustomerAccount[] relationshipItems =
            relationships.ToArray();

        RelationshipRole[] roleItems =
            relationshipRoles.ToArray();

        if (relationshipItems.Any(item => item is null))
        {
            throw new ArgumentException(
                "Relationship collection cannot contain null entries.",
                relationshipParameterName);
        }

        if (roleItems.Any(item => item is null))
        {
            throw new ArgumentException(
                "Role collection cannot contain null entries.",
                nameof(relationshipRoles));
        }

        if (relationshipItems.Any(item =>
            item.CustomerId <= 0 ||
            item.AccountId <= 0 ||
            item.RelationshipRoleId <= 0))
        {
            throw new ArgumentException(
                "Relationship identifiers must be positive.",
                relationshipParameterName);
        }

        if (roleItems.Any(item =>
            item.RelationshipRoleId <= 0))
        {
            throw new ArgumentException(
                "Relationship role identifiers must be positive.",
                nameof(relationshipRoles));
        }

        if (relationshipItems.Any(item =>
            item.AccountId != account.AccountId))
        {
            throw new ArgumentException(
                "All relationships must belong to the target account.",
                relationshipParameterName);
        }

        if (relationshipItems
            .GroupBy(item => item.CustomerId)
            .Any(group => group.Count() > 1))
        {
            throw new ArgumentException(
                "Duplicate customer-account relationships are not permitted.",
                relationshipParameterName);
        }

        if (roleItems
            .GroupBy(item => item.RelationshipRoleId)
            .Any(group => group.Count() > 1))
        {
            throw new ArgumentException(
                "Ambiguous relationship role definitions are not permitted.",
                nameof(relationshipRoles));
        }

        Dictionary<long, RelationshipRole> roles =
            roleItems.ToDictionary(
                item => item.RelationshipRoleId);

        if (relationshipItems.Any(item =>
            !roles.ContainsKey(item.RelationshipRoleId)))
        {
            throw new ArgumentException(
                "A matching role definition is required for every relationship.",
                nameof(relationshipRoles));
        }

        if (relationshipItems.Any(item =>
            roles[item.RelationshipRoleId].EffectiveFrom ==
                DateTimeOffset.MinValue ||
            roles[item.RelationshipRoleId].EffectiveFrom >
                utcEffectiveAt))
        {
            throw new ArgumentException(
                "Matching role definitions must be effective at the evaluation timestamp.",
                nameof(relationshipRoles));
        }

        bool hasInvalidChronology =
            utcEffectiveAt < account.CreatedAt ||
            relationshipItems.Any(item =>
                item.EffectiveFrom == DateTimeOffset.MinValue ||
                item.EffectiveFrom.Offset != TimeSpan.Zero ||
                item.EffectiveFrom < account.CreatedAt ||
                item.EffectiveFrom > utcEffectiveAt);

        Dictionary<long, Entry> entries =
            relationshipItems.ToDictionary(
                item => item.CustomerId,
                item => new Entry(
                    item,
                    roles[item.RelationshipRoleId]));

        return new AccountOwnershipSnapshot(
            entries,
            utcEffectiveAt,
            hasInvalidChronology);
    }
}
