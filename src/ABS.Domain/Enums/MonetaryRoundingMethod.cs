namespace ABS.Domain.Enums;

public enum MonetaryRoundingMethod
{
    HalfToEven = 1,

    HalfAwayFromZero = 2,

    TowardZero = 3,

    TowardPositiveInfinity = 4,

    TowardNegativeInfinity = 5
}
