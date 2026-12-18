namespace ABS.Domain.Constants;

public static class AccountProductConstants
{
    public const int ProductCodeMaxLength = 20;

    public const int DescriptionMaxLength = 255;

    public const string SupportedCurrencyCode =
        CurrencyConstants.UsdCode;

    public const long UnassignedAccountProductId = 0L;
}
