using ABS.Domain.Entities;
using ABS.Infrastructure.Persistence.Models.Configuration;

namespace ABS.Infrastructure.Persistence.Mappers;

public static class CurrencyMapper
{
    public static Currency ToDomain(CurrencyRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        return Currency.Reconstitute(
            record.CurrencyId,
            record.CurrencyCode.TrimEnd(),
            record.CurrencyNumericCode.TrimEnd(),
            record.CurrencyName,
            record.MinorUnitDigits,
            record.IsSupported,
            record.IsActive,
            record.CreatedAt,
            record.UpdatedAt);
    }

    public static CurrencyRecord ToRecord(Currency currency)
    {
        ArgumentNullException.ThrowIfNull(currency);

        return new CurrencyRecord
        {
            CurrencyId = currency.CurrencyId,
            CurrencyCode = currency.CurrencyCode,
            CurrencyNumericCode = currency.CurrencyNumericCode,
            CurrencyName = currency.CurrencyName,
            MinorUnitDigits = currency.MinorUnitDigits,
            IsSupported = currency.IsSupported,
            IsActive = currency.IsActive,
            CreatedAt = currency.CreatedAt,
            UpdatedAt = currency.UpdatedAt
        };
    }
}
