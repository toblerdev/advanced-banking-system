using ABS.Domain.Enums;

namespace ABS.Domain.ValueObjects;

public sealed class AccountRestrictionEvaluationResult
{
    public long AccountId { get; }

    public AccountRestrictionOperation Operation { get; }

    public DateTimeOffset EffectiveAt { get; }

    public AccountRestrictionEvaluationStatus Status { get; }

    public IReadOnlyList<long>
        BlockingRestrictionIds { get; }

    internal AccountRestrictionEvaluationResult(
        long accountId,
        AccountRestrictionOperation operation,
        DateTimeOffset effectiveAt,
        AccountRestrictionEvaluationStatus status,
        IEnumerable<long> blockingRestrictionIds)
    {
        ArgumentNullException.ThrowIfNull(
            blockingRestrictionIds);

        AccountId = accountId;
        Operation = operation;
        EffectiveAt = effectiveAt;
        Status = status;

        BlockingRestrictionIds =
            Array.AsReadOnly(
                blockingRestrictionIds
                    .Distinct()
                    .OrderBy(id => id)
                    .ToArray());
    }
}
