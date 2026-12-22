using ABS.Domain.Constants;

namespace ABS.Domain.Entities;

public sealed class Currency
{
    public long CurrencyId { get; }

    public string CurrencyCode { get; }

    public string CurrencyNumericCode { get; }

    public string CurrencyName { get; }

    public int MinorUnitDigits { get; }

    public bool IsSupported { get; }

    public bool IsActive { get; }

    public DateTimeOffset CreatedAt { get; }

    public DateTimeOffset UpdatedAt { get; }

    private Currency(
        long currencyId,
        string currencyCode,
        string currencyNumericCode,
        string currencyName,
        int minorUnitDigits,
        bool isSupported,
        bool isActive,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt)
    {
        if (currencyId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(currencyId));
        }

        if (currencyCode is null ||
            currencyCode.Length !=
                CurrencyConstants.CurrencyCodeLength ||
            currencyCode.Any(
                character => character is < 'A' or > 'Z'))
        {
            throw new ArgumentException(
                "Currency code must contain three uppercase ASCII letters.",
                nameof(currencyCode));
        }

        if (currencyNumericCode is null ||
            currencyNumericCode.Length !=
                CurrencyConstants.CurrencyNumericCodeLength ||
            currencyNumericCode.Any(
                character => character is < '0' or > '9'))
        {
            throw new ArgumentException(
                "Currency numeric code must contain three ASCII digits.",
                nameof(currencyNumericCode));
        }

        if (string.IsNullOrWhiteSpace(currencyName) ||
            currencyName.Length >
                CurrencyConstants.MaxCurrencyNameLength)
        {
            throw new ArgumentException(
                "Currency name is invalid.",
                nameof(currencyName));
        }

        if (minorUnitDigits <
                CurrencyConstants.MinMinorUnitDigits ||
            minorUnitDigits >
                CurrencyConstants.MaxMinorUnitDigits)
        {
            throw new ArgumentOutOfRangeException(
                nameof(minorUnitDigits));
        }

        DateTimeOffset utcCreatedAt =
            createdAt.ToUniversalTime();

        DateTimeOffset utcUpdatedAt =
            updatedAt.ToUniversalTime();

        if (utcCreatedAt == DateTimeOffset.MinValue)
        {
            throw new ArgumentOutOfRangeException(
                nameof(createdAt));
        }

        if (utcUpdatedAt < utcCreatedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(updatedAt));
        }

        CurrencyId = currencyId;
        CurrencyCode = currencyCode;
        CurrencyNumericCode = currencyNumericCode;
        CurrencyName = currencyName;
        MinorUnitDigits = minorUnitDigits;
        IsSupported = isSupported;
        IsActive = isActive;
        CreatedAt = utcCreatedAt;
        UpdatedAt = utcUpdatedAt;
    }

    public static Currency Reconstitute(
        long currencyId,
        string currencyCode,
        string currencyNumericCode,
        string currencyName,
        int minorUnitDigits,
        bool isSupported,
        bool isActive,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt)
    {
        return new Currency(
            currencyId,
            currencyCode,
            currencyNumericCode,
            currencyName,
            minorUnitDigits,
            isSupported,
            isActive,
            createdAt,
            updatedAt);
    }

    public static Currency CreateUsd(
        DateTimeOffset timestamp)
    {
        return new Currency(
            CurrencyConstants.UsdId,
            CurrencyConstants.UsdCode,
            CurrencyConstants.UsdNumericCode,
            CurrencyConstants.UsdName,
            CurrencyConstants.UsdMinorUnitDigits,
            isSupported: true,
            isActive: true,
            createdAt: timestamp,
            updatedAt: timestamp);
    }

    public static Currency Resolve(
        string currencyCode,
        DateTimeOffset timestamp)
    {
        return currencyCode switch
        {
            CurrencyConstants.UsdCode =>
                CreateUsd(timestamp),

            CurrencyConstants.EurCode =>
                new Currency(
                    CurrencyConstants.EurId,
                    CurrencyConstants.EurCode,
                    CurrencyConstants.EurNumericCode,
                    CurrencyConstants.EurName,
                    CurrencyConstants.EurMinorUnitDigits,
                    isSupported: false,
                    isActive: true,
                    createdAt: timestamp,
                    updatedAt: timestamp),

            CurrencyConstants.JpyCode =>
                new Currency(
                    CurrencyConstants.JpyId,
                    CurrencyConstants.JpyCode,
                    CurrencyConstants.JpyNumericCode,
                    CurrencyConstants.JpyName,
                    CurrencyConstants.JpyMinorUnitDigits,
                    isSupported: false,
                    isActive: true,
                    createdAt: timestamp,
                    updatedAt: timestamp),

            CurrencyConstants.KwdCode =>
                new Currency(
                    CurrencyConstants.KwdId,
                    CurrencyConstants.KwdCode,
                    CurrencyConstants.KwdNumericCode,
                    CurrencyConstants.KwdName,
                    CurrencyConstants.KwdMinorUnitDigits,
                    isSupported: false,
                    isActive: true,
                    createdAt: timestamp,
                    updatedAt: timestamp),

            _ => throw new ArgumentException(
                "Currency code is not recognized.",
                nameof(currencyCode))
        };
    }

    public bool HasSameDefinition(Currency? other)
    {
        return other is not null &&
            CurrencyId == other.CurrencyId &&
            string.Equals(
                CurrencyCode,
                other.CurrencyCode,
                StringComparison.Ordinal) &&
            string.Equals(
                CurrencyNumericCode,
                other.CurrencyNumericCode,
                StringComparison.Ordinal) &&
            MinorUnitDigits == other.MinorUnitDigits;
    }
}
