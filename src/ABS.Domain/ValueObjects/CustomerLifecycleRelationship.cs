using ABS.Domain.Entities;

namespace ABS.Domain.ValueObjects;

public sealed class CustomerLifecycleRelationship
{
    public CustomerAccount Relationship { get; }

    public BankAccount Account { get; }

    public RelationshipRole Role { get; }

    public CustomerLifecycleRelationship(
        CustomerAccount relationship,
        BankAccount account,
        RelationshipRole role)
    {
        ArgumentNullException.ThrowIfNull(relationship);
        ArgumentNullException.ThrowIfNull(account);
        ArgumentNullException.ThrowIfNull(role);

        Relationship = relationship;
        Account = account;
        Role = role;
    }
}
