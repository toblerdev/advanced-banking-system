using ABS.Domain.Constants;
using ABS.Domain.Entities;
using Xunit;

namespace ABS.UnitTests;

public class AccountTypeTests
{
    private static readonly DateTimeOffset TestTimestamp =
        new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(1L, "CK",
        AccountTypeConstants.CheckingId,
        AccountTypeConstants.CheckingCode)]
    [InlineData(2L, "SV",
        AccountTypeConstants.SavingsId,
        AccountTypeConstants.SavingsCode)]
    public void AccountTypeConstants_MatchApprovedValues(
        long expectedId,
        string expectedCode,
        long actualId,
        string actualCode)
    {
        Assert.Equal(expectedId, actualId);
        Assert.Equal(expectedCode, actualCode);
    }

    [Theory]
    [InlineData(
        AccountTypeConstants.CheckingId,
        AccountTypeConstants.CheckingCode,
        "Checking")]
    [InlineData(
        AccountTypeConstants.SavingsId,
        AccountTypeConstants.SavingsCode,
        "Savings")]
    public void AccountType_HasCorrectReferenceValues(
        long expectedId,
        string expectedCode,
        string expectedDescription)
    {
        AccountType accountType =
            CreateAccountType(expectedId, TestTimestamp);

        Assert.Equal(expectedId, accountType.AccountTypeId);
        Assert.Equal(expectedCode, accountType.AccountTypeCode);
        Assert.Equal(expectedDescription, accountType.Description);
        Assert.True(accountType.IsAssignable);
    }

    [Theory]
    [InlineData(AccountTypeConstants.CheckingCode)]
    [InlineData(AccountTypeConstants.SavingsCode)]
    public void AccountTypeCode_HasValidFormat(string code)
    {
        Assert.Matches(@"\A[A-Z]{2}\z", code);
    }

    [Fact]
    public void AccountTypes_HaveUniqueIdentifiersAndCodes()
    {
        AccountType[] accountTypes =
        {
            AccountType.CreateChecking(TestTimestamp),
            AccountType.CreateSavings(TestTimestamp)
        };

        Assert.Equal(
            accountTypes.Length,
            accountTypes.Select(a => a.AccountTypeId)
                .Distinct()
                .Count());

        Assert.Equal(
            accountTypes.Length,
            accountTypes.Select(a => a.AccountTypeCode)
                .Distinct()
                .Count());
    }

    [Theory]
    [InlineData(AccountTypeConstants.CheckingId)]
    [InlineData(AccountTypeConstants.SavingsId)]
    public void AccountType_InitializesAuditTimestamps(
        long accountTypeId)
    {
        AccountType accountType =
            CreateAccountType(accountTypeId, TestTimestamp);

        Assert.Equal(TestTimestamp, accountType.CreatedAt);
        Assert.Equal(TestTimestamp, accountType.UpdatedAt);
        Assert.Equal(accountType.CreatedAt, accountType.UpdatedAt);
    }

    [Theory]
    [InlineData(AccountTypeConstants.CheckingId)]
    [InlineData(AccountTypeConstants.SavingsId)]
    public void AccountType_NormalizesTimestampsToUtc(
        long accountTypeId)
    {
        DateTimeOffset localTimestamp =
            new(2026, 12, 8, 14, 0, 0,
                TimeSpan.FromHours(8));

        DateTimeOffset expectedUtcTimestamp =
            new(2026, 12, 8, 6, 0, 0,
                TimeSpan.Zero);

        AccountType accountType =
            CreateAccountType(accountTypeId, localTimestamp);

        Assert.Equal(expectedUtcTimestamp, accountType.CreatedAt);
        Assert.Equal(expectedUtcTimestamp, accountType.UpdatedAt);

        Assert.Equal(TimeSpan.Zero, accountType.CreatedAt.Offset);
        Assert.Equal(TimeSpan.Zero, accountType.UpdatedAt.Offset);
    }

    private static AccountType CreateAccountType(
        long accountTypeId,
        DateTimeOffset timestamp)
    {
        return accountTypeId switch
        {
            AccountTypeConstants.CheckingId =>
                AccountType.CreateChecking(timestamp),

            AccountTypeConstants.SavingsId =>
                AccountType.CreateSavings(timestamp),

            _ => throw new ArgumentOutOfRangeException(
                nameof(accountTypeId))
        };
    }
}
