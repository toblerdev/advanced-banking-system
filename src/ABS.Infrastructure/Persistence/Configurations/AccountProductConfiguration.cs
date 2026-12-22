using ABS.Domain.Constants;
using ABS.Infrastructure.Persistence.Models.Account;
using ABS.Infrastructure.Persistence.Models.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ABS.Infrastructure.Persistence.Configurations;

public sealed class AccountProductConfiguration
    : IEntityTypeConfiguration<AccountProductRecord>
{
    public void Configure(EntityTypeBuilder<AccountProductRecord> builder)
    {
        builder.ToTable("account_products", "account", table =>
        {
            table.HasCheckConstraint(
                "ck_account_products_id_positive",
                "account_product_id > 0");

            table.HasCheckConstraint(
                "ck_account_products_code_format",
                "btrim(product_code) ~ '^[A-Z0-9_-]{1,20}$'");

            table.HasCheckConstraint(
                "ck_account_products_description_canonical",
                "length(btrim(description)) > 0 " +
                "AND description = btrim(description)");

            table.HasCheckConstraint(
                "ck_account_products_joint_owners",
                "max_joint_owners IS NULL OR max_joint_owners >= 0");

            table.HasCheckConstraint(
                "ck_account_products_co_borrowers",
                "max_co_borrowers IS NULL OR max_co_borrowers >= 0");

            table.HasCheckConstraint(
                "ck_account_products_dormancy_threshold",
                "dormancy_threshold_days IS NULL OR " +
                "dormancy_threshold_days > 0");

            table.HasCheckConstraint(
                "ck_account_products_minimum_opening",
                "minimum_opening_deposit >= 0");

            table.HasCheckConstraint(
                "ck_account_products_minimum_balance",
                "minimum_balance >= 0");

            table.HasCheckConstraint(
                "ck_account_products_preview_policies",
                "allow_overdraft = FALSE " +
                "AND allow_organization_customers = FALSE");

            table.HasCheckConstraint(
                "ck_account_products_timestamp_order",
                "created_at <= effective_from " +
                "AND created_at <= updated_at");
        });

        builder.Property(x => x.Version)
            .HasColumnName("xmin")
            .IsRowVersion();

        builder.HasKey(x => x.AccountProductId)
            .HasName("pk_account_products");

        builder.Property(x => x.AccountProductId)
            .HasColumnName("account_product_id")
            .HasColumnType("bigint")
            .UseIdentityByDefaultColumn();

        builder.Property(x => x.AccountTypeId)
            .HasColumnName("account_type_id")
            .HasColumnType("bigint")
            .IsRequired();

        builder.HasOne<AccountTypeRecord>()
            .WithMany()
            .HasForeignKey(x => x.AccountTypeId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_account_products_account_types");

        builder.Property(x => x.ProductCode)
            .HasColumnName("product_code")
            .HasColumnType(
                $"character({AccountProductConstants.ProductCodeMaxLength})")
            .IsRequired();

        builder.HasIndex(x => x.ProductCode)
            .IsUnique()
            .HasDatabaseName("uq_account_products_product_code");

        builder.Property(x => x.Description)
            .HasColumnName("description")
            .HasColumnType(
                $"character varying({AccountProductConstants.DescriptionMaxLength})")
            .IsRequired();

        builder.Property(x => x.CurrencyId)
            .HasColumnName("currency_id")
            .HasColumnType("bigint")
            .IsRequired();

        builder.HasOne(x => x.Currency)
            .WithMany()
            .HasForeignKey(x => x.CurrencyId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_account_products_currencies");

        builder.HasAlternateKey(
            x => new { x.AccountProductId, x.CurrencyId })
            .HasName("uq_account_products_id_currency");

        builder.Property(x => x.MaxJointOwners)
            .HasColumnName("max_joint_owners")
            .HasColumnType("integer");

        builder.Property(x => x.MaxCoBorrowers)
            .HasColumnName("max_co_borrowers")
            .HasColumnType("integer");

        builder.Property(x => x.DormancyEnabled)
            .HasColumnName("dormancy_enabled")
            .HasColumnType("boolean");

        builder.Property(x => x.DormancyThresholdDays)
            .HasColumnName("dormancy_threshold_days")
            .HasColumnType("integer");

        builder.Property(x => x.AllowDormantDeposits)
            .HasColumnName("allow_dormant_deposits")
            .HasColumnType("boolean");

        builder.Property(x => x.RequireDormancyReactivation)
            .HasColumnName("require_dormancy_reactivation")
            .HasColumnType("boolean");

        builder.Property(x => x.MinimumOpeningDeposit)
            .HasColumnName("minimum_opening_deposit")
            .HasColumnType("numeric(19,4)")
            .IsRequired();

        builder.Property(x => x.MinimumBalance)
            .HasColumnName("minimum_balance")
            .HasColumnType("numeric(19,4)")
            .IsRequired();

        builder.Property(x => x.AllowOverdraft)
            .HasColumnName("allow_overdraft")
            .HasColumnType("boolean")
            .IsRequired();

        builder.Property(x => x.AllowIndividualCustomers)
            .HasColumnName("allow_individual_customers")
            .HasColumnType("boolean")
            .IsRequired();

        builder.Property(x => x.AllowOrganizationCustomers)
            .HasColumnName("allow_organization_customers")
            .HasColumnType("boolean")
            .IsRequired();

        builder.Property(x => x.IsAssignable)
            .HasColumnName("is_assignable")
            .HasColumnType("boolean")
            .IsRequired();

        builder.Property(x => x.EffectiveFrom)
            .HasColumnName("effective_from")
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
