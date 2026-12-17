namespace ABS.Domain.ValueObjects;

public sealed class CustomerDeathConfirmation
{
    public long CustomerId { get; }

    public DateTimeOffset ConfirmedAt { get; }

    public CustomerDeathConfirmation(
        long customerId,
        DateTimeOffset confirmedAt)
    {
        if (customerId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(customerId),
                "Customer identity must be greater than zero.");
        }

        DateTimeOffset utcConfirmedAt =
            confirmedAt.ToUniversalTime();

        if (utcConfirmedAt == DateTimeOffset.MinValue)
        {
            throw new ArgumentOutOfRangeException(
                nameof(confirmedAt),
                "Confirmation timestamp must be valid.");
        }

        CustomerId = customerId;
        ConfirmedAt = utcConfirmedAt;
    }
}
