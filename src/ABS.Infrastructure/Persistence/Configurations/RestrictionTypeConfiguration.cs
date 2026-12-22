using ABS.Domain.Constants;
using ABS.Infrastructure.Persistence.Models.Account;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ABS.Infrastructure.Persistence.Configurations;

public sealed class RestrictionTypeConfiguration
    : IEntityTypeConfiguration<RestrictionTypeRecord>
{
    public void Configure(EntityTypeBuilder<RestrictionTypeRecord> builder)
    {
        builder.ToTable("restriction_types", "account", table =>
        {
            table.HasCheckConstraint(
                "ck_restriction_types_id_positive",
                "restriction_type_id > 0");

            table.HasCheckConstraint(
                "ck_restriction_types_code_format",
                "restriction_code ~ '^[A-Z0-9_-]{1,20}$'");

            table.HasCheckConstraint(
                "ck_restriction_types_description_canonical",
                "length(btrim(description)) > 0 " +
                "AND description = btrim(description)");

            table.HasCheckConstraint(
                "ck_restriction_types_blocking_flags",
                "(block_deposits::integer + " +
                "block_withdrawals::integer + " +
                "block_transfers_in::integer + " +
                "block_transfers_out::integer + " +
                "block_account_closure::integer + " +
                "block_ownership_changes::integer) >= 1");

            table.HasCheckConstraint(
                "ck_restriction_types_timestamp_order",
                "created_at <= effective_from " +
                "AND effective_from <= updated_at");
        });

        builder.HasKey(x => x.RestrictionTypeId)
            .HasName("pk_restriction_types");

        builder.Property(x => x.RestrictionTypeId)
            .HasColumnName("restriction_type_id")
            .HasColumnType("bigint")
            .UseIdentityByDefaultColumn();

        builder.Property(x => x.RestrictionCode)
            .HasColumnName("restriction_code")
            .HasColumnType(
                $"character varying({RestrictionTypeConstants.RestrictionCodeMaxLength})")
            .IsRequired();

        builder.HasIndex(x => x.RestrictionCode)
            .IsUnique()
            .HasDatabaseName("uq_restriction_types_restriction_code");

        builder.Property(x => x.Description)
            .HasColumnName("description")
            .HasColumnType(
                $"character varying({RestrictionTypeConstants.DescriptionMaxLength})")
            .IsRequired();

        ConfigureBoolean(builder, x => x.BlockDeposits, "block_deposits");
        ConfigureBoolean(builder, x => x.BlockWithdrawals, "block_withdrawals");
        ConfigureBoolean(builder, x => x.BlockTransfersIn, "block_transfers_in");
        ConfigureBoolean(builder, x => x.BlockTransfersOut, "block_transfers_out");
        ConfigureBoolean(builder, x => x.BlockAccountClosure, "block_account_closure");
        ConfigureBoolean(builder, x => x.BlockOwnershipChanges, "block_ownership_changes");
        ConfigureBoolean(builder, x => x.IsAssignable, "is_assignable");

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

    private static void ConfigureBoolean(
        EntityTypeBuilder<RestrictionTypeRecord> builder,
        System.Linq.Expressions.Expression<
            Func<RestrictionTypeRecord, bool>> property,
        string columnName)
    {
        builder.Property(property)
            .HasColumnName(columnName)
            .HasColumnType("boolean")
            .IsRequired();
    }
}
