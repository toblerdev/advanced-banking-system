using ABS.Domain.Entities;
using ABS.Infrastructure.Persistence;
using ABS.Infrastructure.Persistence.Mappers;
using ABS.Infrastructure.Persistence.Models.Configuration;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ABS.UnitTests;

public sealed class CurrencyPersistenceTests
{
    private static readonly DateTimeOffset CreatedAt =
        new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset UpdatedAt =
        new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void BankingModel_MapsCurrencyToApprovedSchema()
    {
        var options = new DbContextOptionsBuilder<BankingDbContext>()
            .UseNpgsql("Host=localhost;Database=abs_model_metadata")
            .Options;

        using var context = new BankingDbContext(options);

        var entity = context.Model.FindEntityType(typeof(CurrencyRecord));

        Assert.NotNull(entity);
        Assert.Equal("configuration", entity.GetSchema());
        Assert.Equal("currencies", entity.GetTableName());

        var key = entity.FindPrimaryKey();
        Assert.NotNull(key);
        Assert.Single(key.Properties);
        Assert.Equal("CurrencyId", key.Properties[0].Name);

        var currencyId = entity.FindProperty(nameof(CurrencyRecord.CurrencyId));
        Assert.NotNull(currencyId);
        Assert.Equal(
            Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.Never,
            currencyId.ValueGenerated);

        Assert.Equal(
            "smallint",
            entity.FindProperty(nameof(CurrencyRecord.MinorUnitDigits))!
                .GetColumnType());

        Assert.Equal(
            "timestamp(6) with time zone",
            entity.FindProperty(nameof(CurrencyRecord.CreatedAt))!
                .GetColumnType());
    }

    [Fact]
    public void Mapper_PreservesAuthoritativeCurrencyMetadata()
    {
        var record = new CurrencyRecord
        {
            CurrencyId = 1,
            CurrencyCode = "USD",
            CurrencyNumericCode = "840",
            CurrencyName = "US Dollar",
            MinorUnitDigits = 2,
            IsSupported = false,
            IsActive = false,
            CreatedAt = CreatedAt,
            UpdatedAt = UpdatedAt
        };

        Currency currency = CurrencyMapper.ToDomain(record);

        Assert.Equal(record.CurrencyId, currency.CurrencyId);
        Assert.Equal(record.CurrencyCode, currency.CurrencyCode);
        Assert.False(currency.IsSupported);
        Assert.False(currency.IsActive);
        Assert.Equal(UpdatedAt, currency.UpdatedAt);

        CurrencyRecord roundTrip = CurrencyMapper.ToRecord(currency);

        Assert.Equal(record.CurrencyId, roundTrip.CurrencyId);
        Assert.Equal(record.CurrencyNumericCode, roundTrip.CurrencyNumericCode);
        Assert.Equal(record.CreatedAt, roundTrip.CreatedAt);
        Assert.Equal(record.UpdatedAt, roundTrip.UpdatedAt);
        Assert.False(roundTrip.IsSupported);
    }

    [Fact]
    public void Mapper_RejectsInvalidPersistedCurrency()
    {
        var record = new CurrencyRecord
        {
            CurrencyId = 1,
            CurrencyCode = "usd",
            CurrencyNumericCode = "840",
            CurrencyName = "US Dollar",
            MinorUnitDigits = 2,
            IsSupported = true,
            IsActive = true,
            CreatedAt = CreatedAt,
            UpdatedAt = UpdatedAt
        };

        Assert.Throws<ArgumentException>(
            () => CurrencyMapper.ToDomain(record));
    }
}
