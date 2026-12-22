using ABS.Infrastructure.Persistence.Models.Account;
using ABS.Infrastructure.Persistence.Models.Customer;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ABS.Infrastructure.Persistence.Configurations;

public sealed class CustomerAccountConfiguration
    : IEntityTypeConfiguration<CustomerAccountRecord>
{
    public void Configure(EntityTypeBuilder<CustomerAccountRecord> builder)
    {
        builder.ToTable("customer_accounts", "account", table =>
        {
            table.HasCheckConstraint(
                "ck_customer_accounts_customer_id_positive",
                "customer_id > 0");

            table.HasCheckConstraint(
                "ck_customer_accounts_account_id_positive",
                "account_id > 0");

            table.HasCheckConstraint(
                "ck_customer_accounts_role_id_positive",
                "relationship_role_id > 0");
        });

        builder.HasKey(x => new
        {
            x.CustomerId,
            x.AccountId
        })
        .HasName("pk_customer_accounts");

        builder.Property(x => x.CustomerId)
            .HasColumnName("customer_id")
            .HasColumnType("bigint")
            .ValueGeneratedNever();

        builder.Property(x => x.AccountId)
            .HasColumnName("account_id")
            .HasColumnType("bigint")
            .ValueGeneratedNever();

        builder.Property(x => x.RelationshipRoleId)
            .HasColumnName("relationship_role_id")
            .HasColumnType("bigint")
            .IsRequired();

        builder.Property(x => x.EffectiveFrom)
            .HasColumnName("effective_from")
            .HasColumnType("timestamp(6) with time zone")
            .IsRequired();

        builder.HasOne<CustomerRecord>()
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_customer_accounts_customers");

        builder.HasOne<AccountRecord>()
            .WithMany()
            .HasForeignKey(x => x.AccountId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_customer_accounts_accounts");

        builder.HasOne<RelationshipRoleRecord>()
            .WithMany()
            .HasForeignKey(x => x.RelationshipRoleId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_customer_accounts_relationship_roles");

        builder.HasIndex(x => x.AccountId)
            .HasDatabaseName("ix_customer_accounts_account_id");

        builder.HasIndex(x => x.RelationshipRoleId)
            .HasDatabaseName("ix_customer_accounts_relationship_role_id");
    }
}
