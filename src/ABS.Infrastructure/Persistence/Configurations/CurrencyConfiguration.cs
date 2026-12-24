using ABS.Domain.Constants;
using ABS.Infrastructure.Persistence.Models.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ABS.Infrastructure.Persistence.Configurations;

public sealed class CurrencyConfiguration
    : IEntityTypeConfiguration<CurrencyRecord>
{
    public void Configure(EntityTypeBuilder<CurrencyRecord> builder)
    {
        builder.ToTable("currencies", "configuration", table =>
        {
            table.HasCheckConstraint(
                "ck_currencies_currency_id_positive",
                "currency_id > 0");

            table.HasCheckConstraint(
                "ck_currencies_currency_code_format",
                "currency_code ~ '^[A-Z]{3}$'");

            table.HasCheckConstraint(
                "ck_currencies_currency_numeric_code_format",
                "currency_numeric_code ~ '^[0-9]{3}$'");

            table.HasCheckConstraint(
                "ck_currencies_minor_unit_digits",
                $"minor_unit_digits BETWEEN " +
                $"{CurrencyConstants.MinMinorUnitDigits} AND " +
                $"{CurrencyConstants.MaxMinorUnitDigits}");

            table.HasCheckConstraint(
                "ck_currencies_currency_name_not_blank",
                "length(btrim(currency_name)) > 0");

            table.HasCheckConstraint(
                "ck_currencies_timestamp_order",
                "updated_at >= created_at");
        });

        builder.HasKey(x => x.CurrencyId)
            .HasName("pk_currencies");

        builder.Property(x => x.CurrencyId)
            .HasColumnName("currency_id")
            .HasColumnType("bigint")
            .ValueGeneratedNever();

        builder.Property(x => x.CurrencyCode)
            .HasColumnName("currency_code")
            .HasColumnType("character(3)")
            .IsRequired();

        builder.HasIndex(x => x.CurrencyCode)
            .IsUnique()
            .HasDatabaseName("uq_currencies_currency_code");

        builder.Property(x => x.CurrencyNumericCode)
            .HasColumnName("currency_numeric_code")
            .HasColumnType("character(3)")
            .IsRequired();

        builder.HasIndex(x => x.CurrencyNumericCode)
            .IsUnique()
            .HasDatabaseName("uq_currencies_currency_numeric_code");

        builder.Property(x => x.CurrencyName)
            .HasColumnName("currency_name")
            .HasColumnType(
                $"character varying({CurrencyConstants.MaxCurrencyNameLength})")
            .IsRequired();

        builder.Property(x => x.MinorUnitDigits)
            .HasColumnName("minor_unit_digits")
            .HasColumnType("smallint")
            .IsRequired();

        builder.Property(x => x.IsSupported)
            .HasColumnName("is_supported")
            .HasColumnType("boolean")
            .IsRequired();

        builder.Property(x => x.IsActive)
            .HasColumnName("is_active")
            .HasColumnType("boolean")
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp(6) with time zone")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamp(6) with time zone")
            .IsRequired();

        // Permanent reference data: approved ABS-25 USD definition.
        builder.HasData(new CurrencyRecord
        {
            CurrencyId = CurrencyConstants.UsdId,
            CurrencyCode = CurrencyConstants.UsdCode,
            CurrencyNumericCode = CurrencyConstants.UsdNumericCode,
            CurrencyName = CurrencyConstants.UsdName,
            MinorUnitDigits = CurrencyConstants.UsdMinorUnitDigits,
            IsSupported = true,
            IsActive = true,
            CreatedAt = new DateTimeOffset(2026, 12, 24, 0, 0, 0, TimeSpan.Zero),
            UpdatedAt = new DateTimeOffset(2026, 12, 24, 0, 0, 0, TimeSpan.Zero)
        });
    }
}
