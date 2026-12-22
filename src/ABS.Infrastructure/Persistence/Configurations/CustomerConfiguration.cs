using ABS.Domain.Constants;
using ABS.Infrastructure.Persistence.Models.Customer;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ABS.Infrastructure.Persistence.Configurations;

public sealed class CustomerConfiguration
    : IEntityTypeConfiguration<CustomerRecord>
{
    public void Configure(EntityTypeBuilder<CustomerRecord> builder)
    {
        builder.ToTable("customers", "customer", table =>
        {
            table.HasCheckConstraint(
                "ck_customers_id_positive",
                "customer_id > 0");

            table.HasCheckConstraint(
                "ck_customers_number_format",
                "customer_number ~ '^[A-Z0-9_-]{1,20}$'");

            table.HasCheckConstraint(
                "ck_customers_timestamp_order",
                "created_at <= status_effective_from " +
                "AND status_effective_from <= updated_at");
        });

        builder.Property(x => x.Version)
            .HasColumnName("xmin")
            .IsRowVersion();

        builder.HasKey(x => x.CustomerId)
            .HasName("pk_customers");

        builder.Property(x => x.CustomerId)
            .HasColumnName("customer_id")
            .HasColumnType("bigint")
            .UseIdentityByDefaultColumn();

        builder.Property(x => x.CustomerNumber)
            .HasColumnName("customer_number")
            .HasColumnType(
                $"character varying({CustomerConstants.CustomerNumberMaxLength})")
            .IsRequired();

        builder.HasIndex(x => x.CustomerNumber)
            .IsUnique()
            .HasDatabaseName("uq_customers_customer_number");

        builder.Property(x => x.CustomerTypeId)
            .HasColumnName("customer_type_id")
            .HasColumnType("bigint")
            .IsRequired();

        builder.HasOne<CustomerTypeRecord>()
            .WithMany()
            .HasForeignKey(x => x.CustomerTypeId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_customers_customer_types");

        builder.Property(x => x.CustomerStatusId)
            .HasColumnName("customer_status_id")
            .HasColumnType("bigint")
            .IsRequired();

        builder.HasOne<CustomerStatusRecord>()
            .WithMany()
            .HasForeignKey(x => x.CustomerStatusId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_customers_customer_statuses");

        builder.Property(x => x.StatusEffectiveFrom)
            .HasColumnName("status_effective_from")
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

        builder.HasOne(x => x.IndividualCustomer)
            .WithOne(x => x.Customer)
            .HasForeignKey<IndividualCustomerRecord>(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_individual_customers_customers");
    }
}
