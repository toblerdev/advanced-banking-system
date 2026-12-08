namespace ABS.Domain.Constants;

public static class AccountStatusConstants
{
    public const long PendingId = 1L;
    public const string PendingCode = "PE";

    public const long OpenId = 2L;
    public const string OpenCode = "OP";

    public const long DormantId = 3L;
    public const string DormantCode = "DO";

    public const long ClosedId = 4L;
    public const string ClosedCode = "CL";

    public const long CancelledId = 5L;
    public const string CancelledCode = "CA";
}
