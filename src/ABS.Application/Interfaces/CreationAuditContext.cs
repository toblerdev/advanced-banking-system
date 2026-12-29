namespace ABS.Application.Interfaces;

/// <summary>
/// Required audit metadata for an authorized creation operation.
/// Contains no customer personally identifiable information.
/// </summary>
public sealed record CreationAuditContext
{
    public long ActorId { get; }
    public string Reason { get; }
    public Guid CorrelationId { get; }
    public DateTimeOffset OccurredAt { get; }

    public CreationAuditContext(
        long actorId,
        string reason,
        Guid correlationId,
        DateTimeOffset occurredAt)
    {
        if (actorId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(actorId),
                "A positive actor ID is required.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException(
                "An audit reason is required.",
                nameof(reason));
        }

        if (correlationId == Guid.Empty)
        {
            throw new ArgumentException(
                "A nonempty correlation ID is required.",
                nameof(correlationId));
        }

        if (occurredAt == default ||
            occurredAt.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException(
                "Audit timestamp must be a valid UTC timestamp.",
                nameof(occurredAt));
        }

        ActorId = actorId;
        Reason = reason.Trim();
        CorrelationId = correlationId;
        OccurredAt = occurredAt;
    }
}
