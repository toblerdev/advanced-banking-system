using ABS.Domain.Constants;
using ABS.Infrastructure.Persistence.Models.Account;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ABS.Infrastructure.Persistence.Configurations;

public sealed class AccountConfiguration
    : IEntityTypeConfiguration<AccountRecord>
{
    public void Configure(EntityTypeBuilder<AccountRecord> builder)
    {
        builder.ToTable("accounts", "account", table =>
        {
            table.HasCheckConstraint(
                "ck_accounts_id_positive",
                "account_id > 0");

            table.HasCheckConstraint(
                "ck_accounts_number_format",
                "account_number ~ '^[0-9]{1,20}$'");

            table.HasCheckConstraint(
                "ck_accounts_timestamp_order",
                "created_at <= updated_at " +
                "AND status_effective_from BETWEEN created_at AND updated_at " +
                "AND product_effective_from BETWEEN created_at AND updated_at");
        });

        builder.Property(x => x.Version)
            .HasColumnName("xmin")
            .IsRowVersion();

        builder.HasKey(x => x.AccountId)
            .HasName("pk_accounts");

        builder.Property(x => x.AccountId)
            .HasColumnName("account_id")
            .HasColumnType("bigint")
            .UseIdentityByDefaultColumn();

        builder.Property(x => x.AccountNumber)
            .HasColumnName("account_number")
            .HasColumnType(
                $"character varying({BankAccountConstants.AccountNumberMaxLength})")
            .IsRequired();

        builder.HasIndex(x => x.AccountNumber)
            .IsUnique()
            .HasDatabaseName("uq_accounts_account_number");

        builder.Property(x => x.AccountProductId)
            .HasColumnName("account_product_id")
            .HasColumnType("bigint")
            .IsRequired();

        builder.Property(x => x.CurrencyId)
            .HasColumnName("currency_id")
            .HasColumnType("bigint")
            .IsRequired();

        builder.HasOne(x => x.Product)
            .WithMany()
            .HasForeignKey(x => new
            {
                x.AccountProductId,
                x.CurrencyId
            })
            .HasPrincipalKey(x => new
            {
                x.AccountProductId,
                x.CurrencyId
            })
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_accounts_product_currency");

        builder.Property(x => x.AccountStatusId)
            .HasColumnName("account_status_id")
            .HasColumnType("bigint")
            .IsRequired();

        builder.HasOne<AccountStatusRecord>()
            .WithMany()
            .HasForeignKey(x => x.AccountStatusId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_accounts_account_statuses");

        builder.Property(x => x.CurrentBalance)
            .HasColumnName("current_balance")
            .HasColumnType("numeric(19,4)")
            .IsRequired();

        builder.Property(x => x.StatusEffectiveFrom)
            .HasColumnName("status_effective_from")
            .HasColumnType("timestamp(6) with time zone")
            .IsRequired();

        builder.Property(x => x.ProductEffectiveFrom)
            .HasColumnName("product_effective_from")
            .HasColumnType("timestamp(6) with time zone")
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp(6) with time zone")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamp(6) with time zone")
            .IsRequired();
    }
}
