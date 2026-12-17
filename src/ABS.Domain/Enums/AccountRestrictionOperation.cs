namespace ABS.Domain.Enums;

public enum AccountRestrictionOperation
{
    Unspecified = 0,
    Deposit = 1,
    Withdrawal = 2,
    TransferIn = 3,
    TransferOut = 4,
    AccountClosure = 5,
    AccountCancellation = 6,
    OwnershipChange = 7
}
