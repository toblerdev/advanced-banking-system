using ABS.Domain.Constants;

namespace ABS.Domain.Entities;

public sealed class AccountType
{
    public long AccountTypeId { get; }
    public string AccountTypeCode { get; }
    public string Description { get; }
    public bool IsAssignable { get; }
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset UpdatedAt { get; }

    private AccountType(
        long accountTypeId,
        string accountTypeCode,
        string description,
        bool isAssignable,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt)
    {
        AccountTypeId = accountTypeId;
        AccountTypeCode = accountTypeCode;
        Description = description;
        IsAssignable = isAssignable;
        CreatedAt = createdAt.ToUniversalTime();
        UpdatedAt = updatedAt.ToUniversalTime();
    }

    public static AccountType CreateChecking(
        DateTimeOffset timestamp)
    {
        return new AccountType(
            AccountTypeConstants.CheckingId,
            AccountTypeConstants.CheckingCode,
            "Checking",
            true,
            timestamp,
            timestamp);
    }

    public static AccountType CreateSavings(
        DateTimeOffset timestamp)
    {
        return new AccountType(
            AccountTypeConstants.SavingsId,
            AccountTypeConstants.SavingsCode,
            "Savings",
            true,
            timestamp,
            timestamp);
    }
}
