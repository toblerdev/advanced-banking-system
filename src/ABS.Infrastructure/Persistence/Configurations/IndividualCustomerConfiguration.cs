using ABS.Infrastructure.Persistence.Models.Customer;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ABS.Infrastructure.Persistence.Configurations;

public sealed class IndividualCustomerConfiguration
    : IEntityTypeConfiguration<IndividualCustomerRecord>
{
    public void Configure(
        EntityTypeBuilder<IndividualCustomerRecord> builder)
    {
        builder.ToTable("individual_customers", "customer", table =>
        {
            table.HasCheckConstraint(
                "ck_individual_customers_id_positive",
                "customer_id > 0");

            table.HasCheckConstraint(
                "ck_individual_customers_first_name_canonical",
                "length(btrim(first_name)) > 0 " +
                "AND first_name = btrim(first_name)");

            table.HasCheckConstraint(
                "ck_individual_customers_last_name_canonical",
                "length(btrim(last_name)) > 0 " +
                "AND last_name = btrim(last_name)");

            table.HasCheckConstraint(
                "ck_individual_customers_middle_name_canonical",
                "middle_name IS NULL OR " +
                "(length(btrim(middle_name)) > 0 " +
                "AND middle_name = btrim(middle_name))");

            table.HasCheckConstraint(
                "ck_individual_customers_birth_date",
                "date_of_birth > DATE '0001-01-01'");
        });

        builder.HasKey(x => x.CustomerId)
            .HasName("pk_individual_customers");

        builder.Property(x => x.CustomerId)
            .HasColumnName("customer_id")
            .HasColumnType("bigint")
            .ValueGeneratedNever();

        builder.Property(x => x.FirstName)
            .HasColumnName("first_name")
            .HasColumnType("character varying(100)")
            .IsRequired();

        builder.Property(x => x.MiddleName)
            .HasColumnName("middle_name")
            .HasColumnType("character varying(100)");

        builder.Property(x => x.LastName)
            .HasColumnName("last_name")
            .HasColumnType("character varying(100)")
            .IsRequired();

        builder.Property(x => x.DateOfBirth)
            .HasColumnName("date_of_birth")
            .HasColumnType("date")
            .IsRequired();
    }
}
