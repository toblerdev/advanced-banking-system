namespace ABS.Domain.Enums;

public enum ProductReassignmentCompatibilityResult
{
    NotEvaluated = 0,
    Compatible = 1,
    SameProduct = 2,
    AccountNotOpen = 3,
    DestinationNotAssignable = 4,
    CurrentProductNotEffective = 5,
    DestinationProductNotEffective = 6,
    AccountTypeMismatch = 7,
    CurrencyMismatch = 8,
    IndividualCustomersNotAllowed = 9,
    InsufficientMinimumBalance = 10,
    EffectiveAtNotAfterCurrentAssignment = 11,
    EffectiveAtBeforeAccountUpdatedAt = 12
}
