using ABS.Domain.Entities;
using ABS.Infrastructure.Persistence.Models.Customer;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ABS.Infrastructure.Persistence.Configurations;

public sealed class CustomerStatusConfiguration
    : IEntityTypeConfiguration<CustomerStatusRecord>
{
    public void Configure(EntityTypeBuilder<CustomerStatusRecord> builder)
    {
        builder.ToTable("customer_statuses", "customer", table =>
        {
            table.HasCheckConstraint(
                "ck_customer_statuses_id_positive",
                "customer_status_id > 0");

            table.HasCheckConstraint(
                "ck_customer_statuses_code_format",
                "customer_status_code ~ '^[A-Z]{2}$'");

            table.HasCheckConstraint(
                "ck_customer_statuses_description_not_blank",
                "length(btrim(description)) > 0");
        });

        builder.HasKey(x => x.CustomerStatusId)
            .HasName("pk_customer_statuses");

        builder.Property(x => x.CustomerStatusId)
            .HasColumnName("customer_status_id")
            .HasColumnType("bigint")
            .ValueGeneratedNever();

        builder.Property(x => x.CustomerStatusCode)
            .HasColumnName("customer_status_code")
            .HasColumnType("character(2)")
            .IsRequired();

        builder.HasIndex(x => x.CustomerStatusCode)
            .IsUnique()
            .HasDatabaseName("uq_customer_statuses_code");

        builder.Property(x => x.Description)
            .HasColumnName("description")
            .HasColumnType("character varying(100)")
            .IsRequired();

        // ABS-126: System-defined customer statuses.
        builder.HasData(
            new[]
            {
                CustomerStatus.Pending,
                CustomerStatus.Active,
                CustomerStatus.Inactive,
                CustomerStatus.Deceased
            }.Select(status => new CustomerStatusRecord
            {
                CustomerStatusId = status.CustomerStatusId,
                CustomerStatusCode = status.CustomerStatusCode,
                Description = status.Description
            })
        );
    }
}
