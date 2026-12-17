using ABS.Domain.Constants;

namespace ABS.Domain.Validation;

internal static class AccountLifecycleTransitionPolicy
{
    internal static bool IsPermitted(
        long previousAccountStatusId,
        long newAccountStatusId)
    {
        return (
            previousAccountStatusId,
            newAccountStatusId) switch
        {
            (
                AccountStatusConstants.PendingId,
                AccountStatusConstants.OpenId
                or AccountStatusConstants.CancelledId
            ) => true,

            (
                AccountStatusConstants.OpenId,
                AccountStatusConstants.DormantId
                or AccountStatusConstants.ClosedId
            ) => true,

            (
                AccountStatusConstants.DormantId,
                AccountStatusConstants.OpenId
                or AccountStatusConstants.ClosedId
            ) => true,

            _ => false
        };
    }
}
