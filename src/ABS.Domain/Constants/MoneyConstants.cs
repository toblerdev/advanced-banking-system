namespace ABS.Domain.Constants;

public static class MoneyConstants
{
    public const int StoragePrecision = 19;
    public const int StorageScale = 4;

    public const int MaxIntegerDigits =
        StoragePrecision - StorageScale;

    public const decimal MaxStorageAmount =
        999_999_999_999_999.9999m;

    public const decimal MinStorageAmount =
        -MaxStorageAmount;

    public const decimal ZeroAmount = 0m;
}
