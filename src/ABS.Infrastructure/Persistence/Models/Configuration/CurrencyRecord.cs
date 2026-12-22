namespace ABS.Infrastructure.Persistence.Models.Configuration;

/// <summary>
/// Database representation of a currency reference definition.
/// </summary>
public sealed class CurrencyRecord
{
    public long CurrencyId { get; set; }

    public string CurrencyCode { get; set; } = null!;

    public string CurrencyNumericCode { get; set; } = null!;

    public string CurrencyName { get; set; } = null!;

    public int MinorUnitDigits { get; set; }

    public bool IsSupported { get; set; }

    public bool IsActive { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
