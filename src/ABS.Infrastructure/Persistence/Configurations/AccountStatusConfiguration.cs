using ABS.Domain.Entities;
using ABS.Infrastructure.Persistence.Models.Account;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ABS.Infrastructure.Persistence.Configurations;

public sealed class AccountStatusConfiguration
    : IEntityTypeConfiguration<AccountStatusRecord>
{
    public void Configure(EntityTypeBuilder<AccountStatusRecord> builder)
    {
        builder.ToTable("account_statuses", "account", table =>
        {
            table.HasCheckConstraint(
                "ck_account_statuses_id_positive",
                "account_status_id > 0");

            table.HasCheckConstraint(
                "ck_account_statuses_code_format",
                "account_status_code ~ '^[A-Z]{2}$'");

            table.HasCheckConstraint(
                "ck_account_statuses_description_not_blank",
                "length(btrim(description)) > 0");
        });

        builder.HasKey(x => x.AccountStatusId)
            .HasName("pk_account_statuses");

        builder.Property(x => x.AccountStatusId)
            .HasColumnName("account_status_id")
            .HasColumnType("bigint")
            .ValueGeneratedNever();

        builder.Property(x => x.AccountStatusCode)
            .HasColumnName("account_status_code")
            .HasColumnType("character(2)")
            .IsRequired();

        builder.HasIndex(x => x.AccountStatusCode)
            .IsUnique()
            .HasDatabaseName("uq_account_statuses_code");

        builder.Property(x => x.Description)
            .HasColumnName("description")
            .HasColumnType("character varying(100)")
            .IsRequired();

        // ABS-126: System-defined account statuses.
        builder.HasData(
            new[]
            {
                AccountStatus.Pending,
                AccountStatus.Open,
                AccountStatus.Dormant,
                AccountStatus.Closed,
                AccountStatus.Cancelled
            }.Select(status => new AccountStatusRecord
            {
                AccountStatusId = status.AccountStatusId,
                AccountStatusCode = status.AccountStatusCode,
                Description = status.Description
            })
        );
    }
}
