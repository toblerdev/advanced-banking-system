namespace ABS.Infrastructure.Persistence.Models.Audit;

/// <summary>
/// Persistence representation of a successful customer or account
/// creation event. Contains no customer PII.
/// </summary>
public sealed class CreationAuditRecord
{
    public long CreationAuditId { get; set; }

    public string EntityType { get; set; } = null!;

    public long EntityId { get; set; }

    public long ActorId { get; set; }

    public DateTimeOffset OccurredAt { get; set; }

    public Guid CorrelationId { get; set; }

    public string Reason { get; set; } = null!;
}
