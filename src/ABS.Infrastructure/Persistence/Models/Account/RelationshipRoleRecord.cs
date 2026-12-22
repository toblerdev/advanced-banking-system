namespace ABS.Infrastructure.Persistence.Models.Account;

public sealed class RelationshipRoleRecord
{
    public long RelationshipRoleId { get; set; }

    public string RoleCode { get; set; } = null!;
    public string Description { get; set; } = null!;

    public bool IsPrimaryOwner { get; set; }
    public bool IsJointOwner { get; set; }
    public bool IsPrimaryBorrower { get; set; }
    public bool IsCoBorrower { get; set; }

    public bool CanViewBalance { get; set; }
    public bool CanViewTransactions { get; set; }
    public bool CanDeposit { get; set; }
    public bool CanWithdraw { get; set; }
    public bool CanTransfer { get; set; }
    public bool CanCloseAccount { get; set; }
    public bool CanManageSigners { get; set; }
    public bool CanManageBeneficiaries { get; set; }

    public bool IsAssignable { get; set; }

    public DateTimeOffset EffectiveFrom { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
