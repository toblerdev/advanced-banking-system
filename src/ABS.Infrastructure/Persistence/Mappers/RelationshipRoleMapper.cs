using ABS.Domain.Entities;
using ABS.Infrastructure.Persistence.Models.Account;

namespace ABS.Infrastructure.Persistence.Mappers;

public static class RelationshipRoleMapper
{
    public static RelationshipRole ToDomain(RelationshipRoleRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        return RelationshipRole.Reconstitute(
            record.RelationshipRoleId,
            record.RoleCode,
            record.Description,
            record.EffectiveFrom,
            record.CreatedAt,
            record.UpdatedAt,
            record.IsPrimaryOwner,
            record.IsJointOwner,
            record.IsPrimaryBorrower,
            record.IsCoBorrower,
            record.CanViewBalance,
            record.CanViewTransactions,
            record.CanDeposit,
            record.CanWithdraw,
            record.CanTransfer,
            record.CanCloseAccount,
            record.CanManageSigners,
            record.CanManageBeneficiaries,
            record.IsAssignable);
    }

    public static RelationshipRoleRecord ToRecord(RelationshipRole role)
    {
        ArgumentNullException.ThrowIfNull(role);

        return new RelationshipRoleRecord
        {
            RelationshipRoleId = role.RelationshipRoleId,
            RoleCode = role.RoleCode,
            Description = role.Description,
            IsPrimaryOwner = role.IsPrimaryOwner,
            IsJointOwner = role.IsJointOwner,
            IsPrimaryBorrower = role.IsPrimaryBorrower,
            IsCoBorrower = role.IsCoBorrower,
            CanViewBalance = role.CanViewBalance,
            CanViewTransactions = role.CanViewTransactions,
            CanDeposit = role.CanDeposit,
            CanWithdraw = role.CanWithdraw,
            CanTransfer = role.CanTransfer,
            CanCloseAccount = role.CanCloseAccount,
            CanManageSigners = role.CanManageSigners,
            CanManageBeneficiaries = role.CanManageBeneficiaries,
            IsAssignable = role.IsAssignable,
            EffectiveFrom = role.EffectiveFrom,
            CreatedAt = role.CreatedAt,
            UpdatedAt = role.UpdatedAt
        };
    }
}
