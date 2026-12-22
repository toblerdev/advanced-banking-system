using ABS.Domain.Constants;
using ABS.Infrastructure.Persistence.Models.Account;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ABS.Infrastructure.Persistence.Configurations;

public sealed class RelationshipRoleConfiguration
    : IEntityTypeConfiguration<RelationshipRoleRecord>
{
    public void Configure(EntityTypeBuilder<RelationshipRoleRecord> builder)
    {
        builder.ToTable("relationship_roles", "account", table =>
        {
            table.HasCheckConstraint(
                "ck_relationship_roles_id_positive",
                "relationship_role_id > 0");

            table.HasCheckConstraint(
                "ck_relationship_roles_code_format",
                "role_code ~ '^[A-Z0-9_-]{1,20}$'");

            table.HasCheckConstraint(
                "ck_relationship_roles_description_canonical",
                "length(btrim(description)) > 0 " +
                "AND description = btrim(description)");

            table.HasCheckConstraint(
                "ck_relationship_roles_ownership_exclusive",
                "(is_primary_owner::integer + " +
                "is_joint_owner::integer + " +
                "is_primary_borrower::integer + " +
                "is_co_borrower::integer) <= 1");

            table.HasCheckConstraint(
                "ck_relationship_roles_timestamp_order",
                "created_at <= effective_from " +
                "AND created_at <= updated_at");
        });

        builder.HasKey(x => x.RelationshipRoleId)
            .HasName("pk_relationship_roles");

        builder.Property(x => x.RelationshipRoleId)
            .HasColumnName("relationship_role_id")
            .HasColumnType("bigint")
            .UseIdentityByDefaultColumn();

        builder.Property(x => x.RoleCode)
            .HasColumnName("role_code")
            .HasColumnType(
                $"character varying({RelationshipRoleConstants.RoleCodeMaxLength})")
            .IsRequired();

        builder.HasIndex(x => x.RoleCode)
            .IsUnique()
            .HasDatabaseName("uq_relationship_roles_role_code");

        builder.Property(x => x.Description)
            .HasColumnName("description")
            .HasColumnType(
                $"character varying({RelationshipRoleConstants.DescriptionMaxLength})")
            .IsRequired();

        ConfigureBoolean(builder, x => x.IsPrimaryOwner, "is_primary_owner");
        ConfigureBoolean(builder, x => x.IsJointOwner, "is_joint_owner");
        ConfigureBoolean(builder, x => x.IsPrimaryBorrower, "is_primary_borrower");
        ConfigureBoolean(builder, x => x.IsCoBorrower, "is_co_borrower");

        ConfigureBoolean(builder, x => x.CanViewBalance, "can_view_balance");
        ConfigureBoolean(builder, x => x.CanViewTransactions, "can_view_transactions");
        ConfigureBoolean(builder, x => x.CanDeposit, "can_deposit");
        ConfigureBoolean(builder, x => x.CanWithdraw, "can_withdraw");
        ConfigureBoolean(builder, x => x.CanTransfer, "can_transfer");
        ConfigureBoolean(builder, x => x.CanCloseAccount, "can_close_account");
        ConfigureBoolean(builder, x => x.CanManageSigners, "can_manage_signers");
        ConfigureBoolean(builder, x => x.CanManageBeneficiaries, "can_manage_beneficiaries");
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
        EntityTypeBuilder<RelationshipRoleRecord> builder,
        System.Linq.Expressions.Expression<
            Func<RelationshipRoleRecord, bool>> property,
        string columnName)
    {
        builder.Property(property)
            .HasColumnName(columnName)
            .HasColumnType("boolean")
            .IsRequired();
    }
}
