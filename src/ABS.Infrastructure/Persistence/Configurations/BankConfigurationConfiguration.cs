using ABS.Domain.Constants;
using ABS.Infrastructure.Persistence.Models.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ABS.Infrastructure.Persistence.Configurations;

public sealed class BankConfigurationConfiguration
    : IEntityTypeConfiguration<BankConfigurationRecord>
{
    public void Configure(EntityTypeBuilder<BankConfigurationRecord> builder)
    {
        builder.ToTable("bank_configuration", "configuration", table =>
        {
            table.HasCheckConstraint(
                "ck_bank_configuration_singleton_id",
                $"bank_configuration_id = {BankConfigurationConstants.SingletonId}");

            table.HasCheckConstraint(
                "ck_bank_configuration_max_joint_owners",
                "default_max_joint_owners >= 0");

            table.HasCheckConstraint(
                "ck_bank_configuration_max_co_borrowers",
                "default_max_co_borrowers >= 0");

            table.HasCheckConstraint(
                "ck_bank_configuration_dormancy_threshold",
                "default_dormancy_threshold_days > 0");

            table.HasCheckConstraint(
                "ck_bank_configuration_timestamp_order",
                "created_at <= effective_from AND effective_from <= updated_at");
        });

        builder.HasKey(x => x.BankConfigurationId)
            .HasName("pk_bank_configuration");

        builder.Property(x => x.BankConfigurationId)
            .HasColumnName("bank_configuration_id")
            .HasColumnType("bigint")
            .ValueGeneratedNever();

        builder.Property(x => x.BaseCurrencyId)
            .HasColumnName("base_currency_id")
            .HasColumnType("bigint")
            .IsRequired();

        builder.HasOne<CurrencyRecord>()
            .WithMany()
            .HasForeignKey(x => x.BaseCurrencyId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_bank_configuration_base_currency");

        builder.Property(x => x.DefaultMaxJointOwners)
            .HasColumnName("default_max_joint_owners")
            .HasColumnType("integer")
            .IsRequired();

        builder.Property(x => x.DefaultMaxCoBorrowers)
            .HasColumnName("default_max_co_borrowers")
            .HasColumnType("integer")
            .IsRequired();

        builder.Property(x => x.DefaultDormancyEnabled)
            .HasColumnName("default_dormancy_enabled")
            .HasColumnType("boolean")
            .IsRequired();

        builder.Property(x => x.DefaultDormancyThresholdDays)
            .HasColumnName("default_dormancy_threshold_days")
            .HasColumnType("integer")
            .IsRequired();

        builder.Property(x => x.DefaultAllowDormantDeposits)
            .HasColumnName("default_allow_dormant_deposits")
            .HasColumnType("boolean")
            .IsRequired();

        builder.Property(x => x.DefaultRequireDormancyReactivation)
            .HasColumnName("default_require_dormancy_reactivation")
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
