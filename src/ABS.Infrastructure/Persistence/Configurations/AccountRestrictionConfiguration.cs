using ABS.Domain.Constants;
using ABS.Infrastructure.Persistence.Models.Account;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ABS.Infrastructure.Persistence.Configurations;

public sealed class AccountRestrictionConfiguration
    : IEntityTypeConfiguration<AccountRestrictionRecord>
{
    public void Configure(EntityTypeBuilder<AccountRestrictionRecord> builder)
    {
        builder.ToTable("account_restrictions", "account", table =>
        {
            table.HasCheckConstraint(
                "ck_account_restrictions_id_positive",
                "account_restriction_id > 0");

            table.HasCheckConstraint(
                "ck_account_restrictions_account_id_positive",
                "account_id > 0");

            table.HasCheckConstraint(
                "ck_account_restrictions_type_id_positive",
                "restriction_type_id > 0");

            table.HasCheckConstraint(
                "ck_account_restrictions_reason_canonical",
                "length(btrim(reason)) > 0 " +
                "AND reason = btrim(reason) " +
                "AND reason !~ '[[:cntrl:]]'");
        });

        builder.HasKey(x => x.AccountRestrictionId)
            .HasName("pk_account_restrictions");

        builder.Property(x => x.AccountRestrictionId)
            .HasColumnName("account_restriction_id")
            .HasColumnType("bigint")
            .UseIdentityByDefaultColumn();

        builder.Property(x => x.AccountId)
            .HasColumnName("account_id")
            .HasColumnType("bigint")
            .IsRequired();

        builder.HasOne<AccountRecord>()
            .WithMany()
            .HasForeignKey(x => x.AccountId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_account_restrictions_accounts");

        builder.HasIndex(x => x.AccountId)
            .HasDatabaseName("ix_account_restrictions_account_id");

        builder.Property(x => x.RestrictionTypeId)
            .HasColumnName("restriction_type_id")
            .HasColumnType("bigint")
            .IsRequired();

        builder.HasOne<RestrictionTypeRecord>()
            .WithMany()
            .HasForeignKey(x => x.RestrictionTypeId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_account_restrictions_restriction_types");

        builder.HasIndex(x => x.RestrictionTypeId)
            .HasDatabaseName("ix_account_restrictions_restriction_type_id");

        builder.Property(x => x.EffectiveFrom)
            .HasColumnName("effective_from")
            .HasColumnType("timestamp(6) with time zone")
            .IsRequired();

        builder.Property(x => x.Reason)
            .HasColumnName("reason")
            .HasColumnType(
                $"character varying({AccountRestrictionConstants.ReasonMaxLength})")
            .IsRequired();
    }
}
