namespace ABS.Domain.Constants;

public static class CurrencyConstants
{
    public const long UsdId = 1L;
    public const string UsdCode = "USD";
    public const string UsdNumericCode = "840";
    public const string UsdName = "US Dollar";
    public const int UsdMinorUnitDigits = 2;

    public const long EurId = 2L;
    public const string EurCode = "EUR";
    public const string EurNumericCode = "978";
    public const string EurName = "Euro";
    public const int EurMinorUnitDigits = 2;

    public const long JpyId = 4L;
    public const string JpyCode = "JPY";
    public const string JpyNumericCode = "392";
    public const string JpyName = "Yen";
    public const int JpyMinorUnitDigits = 0;

    public const long KwdId = 6L;
    public const string KwdCode = "KWD";
    public const string KwdNumericCode = "414";
    public const string KwdName = "Kuwaiti Dinar";
    public const int KwdMinorUnitDigits = 3;

    public const int CurrencyCodeLength = 3;
    public const int CurrencyNumericCodeLength = 3;
    public const int MaxCurrencyNameLength = 100;

    public const int MinMinorUnitDigits = 0;
    public const int MaxMinorUnitDigits = 4;
}
