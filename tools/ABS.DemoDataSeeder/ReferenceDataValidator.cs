using ABS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ABS.DemoDataSeeder;

internal static class ReferenceDataValidator
{
    public static async Task ValidateAsync(BankingDbContext db)
    {
        bool usd = await db.Currencies.AsNoTracking().AnyAsync(x =>
            x.CurrencyId == 1 &&
            x.CurrencyCode == "USD" &&
            x.CurrencyNumericCode == "840" &&
            x.MinorUnitDigits == 2 &&
            x.IsSupported &&
            x.IsActive);

        bool individual = await db.CustomerTypes.AsNoTracking().AnyAsync(x =>
            x.CustomerTypeId == 1 &&
            x.CustomerTypeCode == "IN" &&
            x.IsAssignable);

        bool activeCustomer = await db.CustomerStatuses.AsNoTracking()
            .AnyAsync(x =>
                x.CustomerStatusId == 2 &&
                x.CustomerStatusCode == "AC");

        bool checking = await db.AccountTypes.AsNoTracking().AnyAsync(x =>
            x.AccountTypeId == 1 &&
            x.AccountTypeCode == "CK" &&
            x.IsAssignable);

        bool savings = await db.AccountTypes.AsNoTracking().AnyAsync(x =>
            x.AccountTypeId == 2 &&
            x.AccountTypeCode == "SV" &&
            x.IsAssignable);

        bool openAccount = await db.AccountStatuses.AsNoTracking()
            .AnyAsync(x =>
                x.AccountStatusId == 2 &&
                x.AccountStatusCode == "OP");

        if (!usd || !individual || !activeCustomer ||
            !checking || !savings || !openAccount)
        {
            throw new InvalidOperationException(
                "Required banking reference data is missing or invalid. " +
                "Synthetic data insertion is prohibited.");
        }

        Console.WriteLine(
            "[PASS] Required banking reference data validated.");
    }
}
