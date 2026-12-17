using ABS.Domain.Constants;

namespace ABS.Domain.ValueObjects;

public sealed class CustomerLifecycleTransition
{
    public long CustomerId { get; }

    public long PreviousCustomerStatusId { get; }

    public long NewCustomerStatusId { get; }

    public DateTimeOffset PreviousStatusEffectiveFrom { get; }

    public DateTimeOffset EffectiveAt { get; }

    public long ActorId { get; }

    public string ChangeReason { get; }

    public bool RequiresManualReview { get; }

    internal CustomerLifecycleTransition(
        long customerId,
        long previousCustomerStatusId,
        long newCustomerStatusId,
        DateTimeOffset previousStatusEffectiveFrom,
        CustomerLifecycleChangeContext changeContext)
    {
        ArgumentNullException.ThrowIfNull(changeContext);

        CustomerId = customerId;
        PreviousCustomerStatusId = previousCustomerStatusId;
        NewCustomerStatusId = newCustomerStatusId;
        PreviousStatusEffectiveFrom = previousStatusEffectiveFrom;

        EffectiveAt = changeContext.EffectiveAt;
        ActorId = changeContext.ActorId;
        ChangeReason = changeContext.ChangeReason;

        RequiresManualReview =
            newCustomerStatusId ==
            CustomerStatusConstants.DeceasedId;
    }
}
