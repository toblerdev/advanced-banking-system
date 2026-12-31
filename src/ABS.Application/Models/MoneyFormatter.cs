using System.Globalization;
using ABS.Domain.ValueObjects;

namespace ABS.Application.Models;

/// <summary>Formats validated money for exact decimal-string API contracts.</summary>
public static class MoneyFormatter
{
    public static string Format(Money money)
    {
        ArgumentNullException.ThrowIfNull(money);
        return money.Amount.ToString(
            $"F{money.Currency.MinorUnitDigits}", CultureInfo.InvariantCulture);
    }
}
