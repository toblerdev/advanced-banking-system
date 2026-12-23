using ABS.Domain.Entities;
using ABS.Infrastructure.Persistence.Models.Customer;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ABS.Infrastructure.Persistence.Configurations;

public sealed class CustomerTypeConfiguration
    : IEntityTypeConfiguration<CustomerTypeRecord>
{
    public void Configure(EntityTypeBuilder<CustomerTypeRecord> builder)
    {
        builder.ToTable("customer_types", "customer", table =>
        {
            table.HasCheckConstraint(
                "ck_customer_types_id_positive",
                "customer_type_id > 0");

            table.HasCheckConstraint(
                "ck_customer_types_code_format",
                "customer_type_code ~ '^[A-Z]{2}$'");

            table.HasCheckConstraint(
                "ck_customer_types_description_not_blank",
                "length(btrim(description)) > 0");
        });

        builder.HasKey(x => x.CustomerTypeId)
            .HasName("pk_customer_types");

        builder.Property(x => x.CustomerTypeId)
            .HasColumnName("customer_type_id")
            .HasColumnType("bigint")
            .ValueGeneratedNever();

        builder.Property(x => x.CustomerTypeCode)
            .HasColumnName("customer_type_code")
            .HasColumnType("character(2)")
            .IsRequired();

        builder.HasIndex(x => x.CustomerTypeCode)
            .IsUnique()
            .HasDatabaseName("uq_customer_types_code");

        builder.Property(x => x.Description)
            .HasColumnName("description")
            .HasColumnType("character varying(100)")
            .IsRequired();

        builder.Property(x => x.IsAssignable)
            .HasColumnName("is_assignable")
            .HasColumnType("boolean")
            .IsRequired();

        // ABS-126: System-defined customer types.
        // Organization is not assignable in the initial release.
        builder.HasData(
            new CustomerTypeRecord
            {
                CustomerTypeId = CustomerType.Individual.CustomerTypeId,
                CustomerTypeCode = CustomerType.Individual.CustomerTypeCode,
                Description = CustomerType.Individual.Description,
                IsAssignable = CustomerType.Individual.IsAssignable
            },
            new CustomerTypeRecord
            {
                CustomerTypeId = CustomerType.Organization.CustomerTypeId,
                CustomerTypeCode = CustomerType.Organization.CustomerTypeCode,
                Description = CustomerType.Organization.Description,
                IsAssignable = CustomerType.Organization.IsAssignable
            }
        );
    }
}
