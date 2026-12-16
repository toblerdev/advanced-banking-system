using ABS.Domain.Constants;

namespace ABS.Domain.Entities;

public sealed class CustomerAccount
{
    public long CustomerId { get; private set; }

    public long AccountId { get; private set; }

    public long RelationshipRoleId { get; private set; }

    public DateTimeOffset EffectiveFrom { get; private set; }

    private CustomerAccount(
        long customerId,
        long accountId,
        long relationshipRoleId,
        DateTimeOffset effectiveFrom)
    {
        CustomerId = customerId;
        AccountId = accountId;
        RelationshipRoleId = relationshipRoleId;
        EffectiveFrom = effectiveFrom;
    }

    public static CustomerAccount Create(
        Customer customer,
        BankAccount account,
        RelationshipRole relationshipRole,
        DateTimeOffset effectiveFrom)
    {
        ArgumentNullException.ThrowIfNull(customer);
        ArgumentNullException.ThrowIfNull(account);
        ArgumentNullException.ThrowIfNull(relationshipRole);

        ValidatePositiveId(
            customer.CustomerId,
            nameof(customer));

        ValidatePositiveId(
            account.AccountId,
            nameof(account));

        ValidatePositiveId(
            relationshipRole.RelationshipRoleId,
            nameof(relationshipRole));

        ValidateEffectiveFrom(effectiveFrom);

        ValidateRelationshipRole(
            account,
            relationshipRole);

        ValidateEffectiveChronology(
            customer,
            account,
            relationshipRole,
            effectiveFrom);

        return new CustomerAccount(
            customer.CustomerId,
            account.AccountId,
            relationshipRole.RelationshipRoleId,
            effectiveFrom);
    }

    public static CustomerAccount Reconstitute(
        long customerId,
        long accountId,
        long relationshipRoleId,
        DateTimeOffset effectiveFrom)
    {
        ValidatePositiveId(
            customerId,
            nameof(customerId));

        ValidatePositiveId(
            accountId,
            nameof(accountId));

        ValidatePositiveId(
            relationshipRoleId,
            nameof(relationshipRoleId));

        ValidateEffectiveFrom(effectiveFrom);

        return new CustomerAccount(
            customerId,
            accountId,
            relationshipRoleId,
            effectiveFrom);
    }

    private static void ValidatePositiveId(
        long identifier,
        string parameterName)
    {
        if (identifier <= 0)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                "A positive persistent ID is required.");
        }
    }

    private static void ValidateEffectiveFrom(
        DateTimeOffset effectiveFrom)
    {
        if (effectiveFrom == default)
        {
            throw new ArgumentOutOfRangeException(
                nameof(effectiveFrom),
                "EffectiveFrom must be explicitly specified.");
        }

        if (effectiveFrom.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException(
                "EffectiveFrom must be expressed in UTC.",
                nameof(effectiveFrom));
        }
    }

    private static void ValidateRelationshipRole(
        BankAccount account,
        RelationshipRole relationshipRole)
    {
        if (!relationshipRole.IsAssignable)
        {
            throw new ArgumentException(
                "The relationship role is not assignable.",
                nameof(relationshipRole));
        }

        bool isDepositAccount =
            account.AccountTypeId ==
                AccountTypeConstants.CheckingId ||
            account.AccountTypeId ==
                AccountTypeConstants.SavingsId;

        bool isBorrowerRole =
            relationshipRole.IsPrimaryBorrower ||
            relationshipRole.IsCoBorrower;

        if (isDepositAccount && isBorrowerRole)
        {
            throw new ArgumentException(
                "Borrower roles cannot be assigned to this account type.",
                nameof(relationshipRole));
        }
    }

    private static void ValidateEffectiveChronology(
        Customer customer,
        BankAccount account,
        RelationshipRole relationshipRole,
        DateTimeOffset effectiveFrom)
    {
        if (effectiveFrom < customer.CreatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(effectiveFrom),
                "EffectiveFrom cannot precede customer creation.");
        }

        if (effectiveFrom < account.CreatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(effectiveFrom),
                "EffectiveFrom cannot precede account creation.");
        }

        if (effectiveFrom < relationshipRole.EffectiveFrom)
        {
            throw new ArgumentOutOfRangeException(
                nameof(effectiveFrom),
                "EffectiveFrom cannot precede the role effective timestamp.");
        }
    }
}
