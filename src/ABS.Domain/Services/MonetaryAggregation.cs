using ABS.Domain.Entities;
using ABS.Domain.ValueObjects;

namespace ABS.Domain.Services;

public static class MonetaryAggregation
{
    public static MonetaryTotal Sum(
        IEnumerable<Money> amounts,
        Currency currency)
    {
        ArgumentNullException.ThrowIfNull(amounts);

        ArgumentNullException.ThrowIfNull(currency);

        MonetaryTotal total =
            MonetaryTotal.Zero(currency);

        foreach (Money amount in amounts)
        {
            ValidateCollectionElement(amount);

            total = total.Add(
                MonetaryTotal.FromMoney(amount));
        }

        return total;
    }

    public static IReadOnlyList<MonetaryTotal> SumByCurrency(
        IEnumerable<Money> amounts)
    {
        ArgumentNullException.ThrowIfNull(amounts);

        Dictionary<long, MonetaryTotal> totalsByCurrencyId =
            new();

        Dictionary<string, long> currencyIdsByCode =
            new(StringComparer.Ordinal);

        foreach (Money amount in amounts)
        {
            ValidateCollectionElement(amount);

            Currency currency = amount.Currency;

            ValidateCurrencyCodeIdentity(
                currency,
                currencyIdsByCode);

            MonetaryTotal monetaryTotal =
                MonetaryTotal.FromMoney(amount);

            if (totalsByCurrencyId.TryGetValue(
                currency.CurrencyId,
                out MonetaryTotal? existingTotal))
            {
                totalsByCurrencyId[currency.CurrencyId] =
                    existingTotal.Add(monetaryTotal);
            }
            else
            {
                totalsByCurrencyId.Add(
                    currency.CurrencyId,
                    monetaryTotal);
            }
        }

        MonetaryTotal[] orderedTotals =
            totalsByCurrencyId.Values
                .OrderBy(
                    total => total.CurrencyCode,
                    StringComparer.Ordinal)
                .ToArray();

        return Array.AsReadOnly(orderedTotals);
    }

    private static void ValidateCollectionElement(
        Money? amount)
    {
        if (amount is null)
        {
            throw new ArgumentException(
                "The monetary collection cannot contain null elements.",
                "amounts");
        }
    }

    private static void ValidateCurrencyCodeIdentity(
        Currency currency,
        Dictionary<string, long> currencyIdsByCode)
    {
        if (currencyIdsByCode.TryGetValue(
            currency.CurrencyCode,
            out long existingCurrencyId))
        {
            if (existingCurrencyId != currency.CurrencyId)
            {
                throw new InvalidOperationException(
                    "Conflicting currency identities were encountered during aggregation.");
            }
        }
        else
        {
            currencyIdsByCode.Add(
                currency.CurrencyCode,
                currency.CurrencyId);
        }
    }
}
