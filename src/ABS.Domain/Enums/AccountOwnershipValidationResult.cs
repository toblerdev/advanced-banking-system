namespace ABS.Domain.Enums;

public enum AccountOwnershipValidationResult
{
    NotEvaluated = 0,

    Valid = 1,
    ValidGrandfathered = 2,

    UnsupportedAccountType = 3,
    UnsupportedAccountStatus = 4,

    PrimaryOwnerRequired = 5,
    MultiplePrimaryOwners = 6,
    JointOwnerLimitExceeded = 7,

    BorrowerRoleNotAllowed = 8,
    RelationshipRoleNotAssignable = 9,

    GrandfatheredOwnershipExpansionNotAllowed = 10,

    CurrentOwnershipInvalid = 11,
    PrimaryOwnerUnchanged = 12,

    CurrentRelationshipsNotAllowed = 13,
    InvalidEffectiveTimestamp = 14
}
