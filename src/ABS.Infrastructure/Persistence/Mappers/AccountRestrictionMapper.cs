using ABS.Domain.Entities;
using ABS.Infrastructure.Persistence.Models.Account;

namespace ABS.Infrastructure.Persistence.Mappers;

public static class AccountRestrictionMapper
{
    public static AccountRestriction ToDomain(AccountRestrictionRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        return AccountRestriction.Reconstitute(
            record.AccountRestrictionId,
            record.AccountId,
            record.RestrictionTypeId,
            record.EffectiveFrom,
            record.Reason);
    }

    public static AccountRestrictionRecord ToRecord(AccountRestriction restriction)
    {
        ArgumentNullException.ThrowIfNull(restriction);

        return new AccountRestrictionRecord
        {
            AccountRestrictionId = restriction.AccountRestrictionId,
            AccountId = restriction.AccountId,
            RestrictionTypeId = restriction.RestrictionTypeId,
            EffectiveFrom = restriction.EffectiveFrom,
            Reason = restriction.Reason
        };
    }
}
