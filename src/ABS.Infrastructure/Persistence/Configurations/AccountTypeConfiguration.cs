using ABS.Domain.Entities;
using ABS.Infrastructure.Persistence.Models.Account;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ABS.Infrastructure.Persistence.Configurations;

public sealed class AccountTypeConfiguration
    : IEntityTypeConfiguration<AccountTypeRecord>
{
    public void Configure(EntityTypeBuilder<AccountTypeRecord> builder)
    {
        builder.ToTable("account_types", "account", table =>
        {
            table.HasCheckConstraint(
                "ck_account_types_id_positive",
                "account_type_id > 0");

            table.HasCheckConstraint(
                "ck_account_types_code_format",
                "account_type_code ~ '^[A-Z]{2}$'");

            table.HasCheckConstraint(
                "ck_account_types_description_not_blank",
                "length(btrim(description)) > 0");

            table.HasCheckConstraint(
                "ck_account_types_timestamp_order",
                "updated_at >= created_at");
        });

        builder.HasKey(x => x.AccountTypeId)
            .HasName("pk_account_types");

        builder.Property(x => x.AccountTypeId)
            .HasColumnName("account_type_id")
            .HasColumnType("bigint")
            .ValueGeneratedNever();

        builder.Property(x => x.AccountTypeCode)
            .HasColumnName("account_type_code")
            .HasColumnType("character(2)")
            .IsRequired();

        builder.HasIndex(x => x.AccountTypeCode)
            .IsUnique()
            .HasDatabaseName("uq_account_types_code");

        builder.Property(x => x.Description)
            .HasColumnName("description")
            .HasColumnType("character varying(100)")
            .IsRequired();

        builder.Property(x => x.IsAssignable)
            .HasColumnName("is_assignable")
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

        // ABS-126: System-defined account types.
        // Fixed UTC baseline ensures deterministic migration seed values.
        DateTimeOffset seedTimestamp =
            new(2026, 12, 21, 0, 0, 0, TimeSpan.Zero);

        builder.HasData(
            new[]
            {
                AccountType.CreateChecking(seedTimestamp),
                AccountType.CreateSavings(seedTimestamp)
            }.Select(type => new AccountTypeRecord
            {
                AccountTypeId = type.AccountTypeId,
                AccountTypeCode = type.AccountTypeCode,
                Description = type.Description,
                IsAssignable = type.IsAssignable,
                CreatedAt = type.CreatedAt,
                UpdatedAt = type.UpdatedAt
            })
        );
    }
}
