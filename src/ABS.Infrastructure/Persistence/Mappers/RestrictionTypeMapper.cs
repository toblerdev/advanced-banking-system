using ABS.Domain.Entities;
using ABS.Infrastructure.Persistence.Models.Account;

namespace ABS.Infrastructure.Persistence.Mappers;

public static class RestrictionTypeMapper
{
    public static RestrictionType ToDomain(RestrictionTypeRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        return RestrictionType.Reconstitute(
            record.RestrictionTypeId,
            record.RestrictionCode,
            record.Description,
            record.EffectiveFrom,
            record.CreatedAt,
            record.UpdatedAt,
            record.BlockDeposits,
            record.BlockWithdrawals,
            record.BlockTransfersIn,
            record.BlockTransfersOut,
            record.BlockAccountClosure,
            record.BlockOwnershipChanges,
            record.IsAssignable);
    }

    public static RestrictionTypeRecord ToRecord(RestrictionType restrictionType)
    {
        ArgumentNullException.ThrowIfNull(restrictionType);

        return new RestrictionTypeRecord
        {
            RestrictionTypeId = restrictionType.RestrictionTypeId,
            RestrictionCode = restrictionType.RestrictionCode,
            Description = restrictionType.Description,

            BlockDeposits = restrictionType.BlockDeposits,
            BlockWithdrawals = restrictionType.BlockWithdrawals,
            BlockTransfersIn = restrictionType.BlockTransfersIn,
            BlockTransfersOut = restrictionType.BlockTransfersOut,
            BlockAccountClosure = restrictionType.BlockAccountClosure,
            BlockOwnershipChanges = restrictionType.BlockOwnershipChanges,

            IsAssignable = restrictionType.IsAssignable,

            EffectiveFrom = restrictionType.EffectiveFrom,
            CreatedAt = restrictionType.CreatedAt,
            UpdatedAt = restrictionType.UpdatedAt
        };
    }
}
