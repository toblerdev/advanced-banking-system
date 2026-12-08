using ABS.Domain.Constants;

namespace ABS.Domain.Entities;

public sealed class AccountStatus
{
    public long AccountStatusId { get; }
    public string AccountStatusCode { get; }
    public string Description { get; }

    private AccountStatus(
        long accountStatusId,
        string accountStatusCode,
        string description)
    {
        AccountStatusId = accountStatusId;
        AccountStatusCode = accountStatusCode;
        Description = description;
    }

    public static AccountStatus Pending { get; } = new(
        AccountStatusConstants.PendingId,
        AccountStatusConstants.PendingCode,
        "Pending");

    public static AccountStatus Open { get; } = new(
        AccountStatusConstants.OpenId,
        AccountStatusConstants.OpenCode,
        "Open");

    public static AccountStatus Dormant { get; } = new(
        AccountStatusConstants.DormantId,
        AccountStatusConstants.DormantCode,
        "Dormant");

    public static AccountStatus Closed { get; } = new(
        AccountStatusConstants.ClosedId,
        AccountStatusConstants.ClosedCode,
        "Closed");

    public static AccountStatus Cancelled { get; } = new(
        AccountStatusConstants.CancelledId,
        AccountStatusConstants.CancelledCode,
        "Cancelled");
}
