using ABS.Domain.Entities;
using ABS.Infrastructure.Persistence.Models.Account;

namespace ABS.Infrastructure.Persistence.Mappers;

public static class CustomerAccountMapper
{
    public static CustomerAccount ToDomain(CustomerAccountRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        return CustomerAccount.Reconstitute(
            record.CustomerId,
            record.AccountId,
            record.RelationshipRoleId,
            record.EffectiveFrom);
    }

    public static CustomerAccountRecord ToRecord(CustomerAccount relationship)
    {
        ArgumentNullException.ThrowIfNull(relationship);

        return new CustomerAccountRecord
        {
            CustomerId = relationship.CustomerId,
            AccountId = relationship.AccountId,
            RelationshipRoleId = relationship.RelationshipRoleId,
            EffectiveFrom = relationship.EffectiveFrom
        };
    }
}
