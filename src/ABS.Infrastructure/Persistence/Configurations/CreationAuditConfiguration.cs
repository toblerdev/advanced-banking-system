using ABS.Infrastructure.Persistence.Models.Audit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ABS.Infrastructure.Persistence.Configurations;

public sealed class CreationAuditConfiguration
    : IEntityTypeConfiguration<CreationAuditRecord>
{
    public void Configure(
        EntityTypeBuilder<CreationAuditRecord> builder)
    {
        builder.ToTable("creation_audits", "audit", table =>
        {
            table.HasCheckConstraint(
                "ck_creation_audits_entity_type",
                "entity_type IN ('CUSTOMER', 'ACCOUNT')");

            table.HasCheckConstraint(
                "ck_creation_audits_entity_id",
                "entity_id > 0");

            table.HasCheckConstraint(
                "ck_creation_audits_actor_id",
                "actor_id > 0");

            table.HasCheckConstraint(
                "ck_creation_audits_correlation_id",
                "correlation_id <> '00000000-0000-0000-0000-000000000000'::uuid");

            table.HasCheckConstraint(
                "ck_creation_audits_reason",
                "length(btrim(reason)) > 0 AND reason = btrim(reason)");
        });

        builder.HasKey(x => x.CreationAuditId);

        builder.Property(x => x.CreationAuditId)
            .HasColumnName("creation_audit_id")
            .UseIdentityByDefaultColumn();

        builder.Property(x => x.EntityType)
            .HasColumnName("entity_type")
            .HasMaxLength(8)
            .IsRequired();

        builder.Property(x => x.EntityId)
            .HasColumnName("entity_id")
            .IsRequired();

        builder.Property(x => x.ActorId)
            .HasColumnName("actor_id")
            .IsRequired();

        builder.Property(x => x.OccurredAt)
            .HasColumnName("occurred_at")
            .HasColumnType("timestamp(6) with time zone")
            .IsRequired();

        builder.Property(x => x.CorrelationId)
            .HasColumnName("correlation_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(x => x.Reason)
            .HasColumnName("reason")
            .HasMaxLength(200)
            .IsRequired();

        builder.HasIndex(x => new
        {
            x.EntityType,
            x.EntityId,
            x.OccurredAt
        })
        .HasDatabaseName(
            "ix_creation_audits_entity_history");

        builder.HasIndex(x => x.CorrelationId)
            .HasDatabaseName(
                "ix_creation_audits_correlation_id");
    }
}
