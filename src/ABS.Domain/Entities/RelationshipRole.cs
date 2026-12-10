using ABS.Domain.Constants;
using ABS.Domain.Validation;

namespace ABS.Domain.Entities;

public sealed class RelationshipRole
{
    // Identity and description
    public long RelationshipRoleId { get; private set; }
    public string RoleCode { get; private set; }
    public string Description { get; private set; }

    // Ownership and borrowing indicators
    public bool IsPrimaryOwner { get; private set; }
    public bool IsJointOwner { get; private set; }
    public bool IsPrimaryBorrower { get; private set; }
    public bool IsCoBorrower { get; private set; }

    // Relationship permissions
    public bool CanViewBalance { get; private set; }
    public bool CanViewTransactions { get; private set; }
    public bool CanDeposit { get; private set; }
    public bool CanWithdraw { get; private set; }
    public bool CanTransfer { get; private set; }
    public bool CanCloseAccount { get; private set; }
    public bool CanManageSigners { get; private set; }
    public bool CanManageBeneficiaries { get; private set; }

    // Lifecycle and auditing
    public bool IsAssignable { get; private set; }
    public DateTimeOffset EffectiveFrom { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private RelationshipRole(
        long relationshipRoleId,
        string roleCode,
        string description,
        bool isPrimaryOwner,
        bool isJointOwner,
        bool isPrimaryBorrower,
        bool isCoBorrower,
        bool canViewBalance,
        bool canViewTransactions,
        bool canDeposit,
        bool canWithdraw,
        bool canTransfer,
        bool canCloseAccount,
        bool canManageSigners,
        bool canManageBeneficiaries,
        bool isAssignable,
        DateTimeOffset timestamp)
    {
        RelationshipRoleId = relationshipRoleId;
        RoleCode = roleCode;
        Description = description;

        IsPrimaryOwner = isPrimaryOwner;
        IsJointOwner = isJointOwner;
        IsPrimaryBorrower = isPrimaryBorrower;
        IsCoBorrower = isCoBorrower;

        CanViewBalance = canViewBalance;
        CanViewTransactions = canViewTransactions;
        CanDeposit = canDeposit;
        CanWithdraw = canWithdraw;
        CanTransfer = canTransfer;
        CanCloseAccount = canCloseAccount;
        CanManageSigners = canManageSigners;
        CanManageBeneficiaries = canManageBeneficiaries;

        IsAssignable = isAssignable;
        EffectiveFrom = timestamp;
        CreatedAt = timestamp;
        UpdatedAt = timestamp;
    }

    public static RelationshipRole Create(
        string roleCode,
        string description,
        DateTimeOffset timestamp,
        bool isPrimaryOwner = false,
        bool isJointOwner = false,
        bool isPrimaryBorrower = false,
        bool isCoBorrower = false,
        bool canViewBalance = false,
        bool canViewTransactions = false,
        bool canDeposit = false,
        bool canWithdraw = false,
        bool canTransfer = false,
        bool canCloseAccount = false,
        bool canManageSigners = false,
        bool canManageBeneficiaries = false,
        bool isAssignable = false)
    {
        string validatedRoleCode = ValidateRoleCode(roleCode);

        string validatedDescription =
            StringValidator.ValidateRequired(
                description,
                RelationshipRoleConstants.DescriptionMaxLength,
                nameof(description));

        ValidateOwnershipIndicators(
            isPrimaryOwner,
            isJointOwner,
            isPrimaryBorrower,
            isCoBorrower);

        DateTimeOffset utcTimestamp =
            timestamp.ToUniversalTime();

        return new RelationshipRole(
            RelationshipRoleConstants.UnassignedRelationshipRoleId,
            validatedRoleCode,
            validatedDescription,
            isPrimaryOwner,
            isJointOwner,
            isPrimaryBorrower,
            isCoBorrower,
            canViewBalance,
            canViewTransactions,
            canDeposit,
            canWithdraw,
            canTransfer,
            canCloseAccount,
            canManageSigners,
            canManageBeneficiaries,
            isAssignable,
            utcTimestamp);
    }

    public static RelationshipRole Reconstitute(
        long relationshipRoleId,
        string roleCode,
        string description,
        DateTimeOffset effectiveFrom,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt,
        bool isPrimaryOwner,
        bool isJointOwner,
        bool isPrimaryBorrower,
        bool isCoBorrower,
        bool canViewBalance,
        bool canViewTransactions,
        bool canDeposit,
        bool canWithdraw,
        bool canTransfer,
        bool canCloseAccount,
        bool canManageSigners,
        bool canManageBeneficiaries,
        bool isAssignable)
    {
        if (relationshipRoleId <=
            RelationshipRoleConstants.UnassignedRelationshipRoleId)
        {
            throw new ArgumentOutOfRangeException(
                nameof(relationshipRoleId),
                "An existing relationship role must have a positive ID.");
        }

        DateTimeOffset utcEffectiveFrom =
            effectiveFrom.ToUniversalTime();

        DateTimeOffset utcCreatedAt =
            createdAt.ToUniversalTime();

        DateTimeOffset utcUpdatedAt =
            updatedAt.ToUniversalTime();

        if (utcUpdatedAt < utcCreatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(updatedAt),
                "UpdatedAt cannot precede CreatedAt.");
        }

        if (utcEffectiveFrom < utcCreatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(effectiveFrom),
                "EffectiveFrom cannot precede CreatedAt.");
        }

        RelationshipRole role = Create(
            roleCode,
            description,
            utcCreatedAt,
            isPrimaryOwner,
            isJointOwner,
            isPrimaryBorrower,
            isCoBorrower,
            canViewBalance,
            canViewTransactions,
            canDeposit,
            canWithdraw,
            canTransfer,
            canCloseAccount,
            canManageSigners,
            canManageBeneficiaries,
            isAssignable);

        role.RelationshipRoleId = relationshipRoleId;
        role.EffectiveFrom = utcEffectiveFrom;
        role.CreatedAt = utcCreatedAt;
        role.UpdatedAt = utcUpdatedAt;

        return role;
    }

    private static string ValidateRoleCode(string roleCode)
    {
        string validatedCode =
            StringValidator.ValidateRequired(
                roleCode,
                RelationshipRoleConstants.RoleCodeMaxLength,
                nameof(roleCode));

        foreach (char character in validatedCode)
        {
            if (!char.IsAsciiLetterOrDigit(character) &&
                character != '_' &&
                character != '-')
            {
                throw new ArgumentException(
                    "Role code may contain only ASCII letters, digits, underscores and hyphens.",
                    nameof(roleCode));
            }
        }

        return validatedCode.ToUpperInvariant();
    }

    private static void ValidateOwnershipIndicators(
        bool isPrimaryOwner,
        bool isJointOwner,
        bool isPrimaryBorrower,
        bool isCoBorrower)
    {
        int activeIndicators =
            (isPrimaryOwner ? 1 : 0) +
            (isJointOwner ? 1 : 0) +
            (isPrimaryBorrower ? 1 : 0) +
            (isCoBorrower ? 1 : 0);

        if (activeIndicators > 1)
        {
            throw new ArgumentException(
                "Ownership and borrowing indicators are mutually exclusive.");
        }
    }
}
