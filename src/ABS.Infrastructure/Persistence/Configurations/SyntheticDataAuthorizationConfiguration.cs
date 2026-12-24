using ABS.Infrastructure.Persistence.Models.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ABS.Infrastructure.Persistence.Configurations;

public sealed class SyntheticDataAuthorizationConfiguration
    : IEntityTypeConfiguration<SyntheticDataAuthorizationRecord>
{
    public void Configure(
        EntityTypeBuilder<SyntheticDataAuthorizationRecord> builder)
    {
        builder.ToTable(
            "synthetic_data_authorizations",
            "configuration");

        builder.HasKey(x => x.DatasetCode)
            .HasName("pk_synthetic_data_authorizations");

        builder.Property(x => x.DatasetCode)
            .HasColumnName("dataset_code")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.IsAuthorized)
            .HasColumnName("is_authorized")
            .IsRequired();

        builder.Property(x => x.AuthorizedAt)
            .HasColumnName("authorized_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(x => x.AuthorizedBy)
            .HasColumnName("authorized_by")
            .HasMaxLength(100)
            .IsRequired();

        builder.ToTable(
            "synthetic_data_authorizations",
            "configuration",
            table =>
            {
                table.HasCheckConstraint(
                    "ck_synthetic_authorizations_dataset_code",
                    "dataset_code ~ '^[A-Z0-9_]{1,50}$'");

                table.HasCheckConstraint(
                    "ck_synthetic_authorizations_authorized_by",
                    "length(btrim(authorized_by)) > 0");
            });
    }
}
