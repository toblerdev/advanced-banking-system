namespace ABS.Domain.Constants;

public static class CustomerStatusConstants
{
    public const long PendingId = 1L;
    public const string PendingCode = "PE";

    public const long ActiveId = 2L;
    public const string ActiveCode = "AC";

    public const long InactiveId = 3L;
    public const string InactiveCode = "IA";

    public const long DeceasedId = 4L;
    public const string DeceasedCode = "DE";
}
