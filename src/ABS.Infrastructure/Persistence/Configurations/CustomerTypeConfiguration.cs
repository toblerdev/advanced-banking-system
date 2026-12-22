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
    }
}
