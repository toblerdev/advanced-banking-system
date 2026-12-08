using ABS.Domain.Constants;
using ABS.Domain.Entities;
using Xunit;

namespace ABS.UnitTests;

public class AccountStatusTests
{
    [Theory]
    [InlineData(1L, "PE",
        AccountStatusConstants.PendingId,
        AccountStatusConstants.PendingCode)]
    [InlineData(2L, "OP",
        AccountStatusConstants.OpenId,
        AccountStatusConstants.OpenCode)]
    [InlineData(3L, "DO",
        AccountStatusConstants.DormantId,
        AccountStatusConstants.DormantCode)]
    [InlineData(4L, "CL",
        AccountStatusConstants.ClosedId,
        AccountStatusConstants.ClosedCode)]
    [InlineData(5L, "CA",
        AccountStatusConstants.CancelledId,
        AccountStatusConstants.CancelledCode)]
    public void AccountStatusConstants_MatchApprovedValues(
        long expectedId,
        string expectedCode,
        long actualId,
        string actualCode)
    {
        Assert.Equal(expectedId, actualId);
        Assert.Equal(expectedCode, actualCode);
    }

    public static TheoryData<AccountStatus, long, string, string>
        AccountStatusReferenceData => new()
    {
        {
            AccountStatus.Pending,
            AccountStatusConstants.PendingId,
            AccountStatusConstants.PendingCode,
            "Pending"
        },
        {
            AccountStatus.Open,
            AccountStatusConstants.OpenId,
            AccountStatusConstants.OpenCode,
            "Open"
        },
        {
            AccountStatus.Dormant,
            AccountStatusConstants.DormantId,
            AccountStatusConstants.DormantCode,
            "Dormant"
        },
        {
            AccountStatus.Closed,
            AccountStatusConstants.ClosedId,
            AccountStatusConstants.ClosedCode,
            "Closed"
        },
        {
            AccountStatus.Cancelled,
            AccountStatusConstants.CancelledId,
            AccountStatusConstants.CancelledCode,
            "Cancelled"
        }
    };

    [Theory]
    [MemberData(nameof(AccountStatusReferenceData))]
    public void AccountStatus_HasCorrectReferenceValues(
        AccountStatus status,
        long expectedId,
        string expectedCode,
        string expectedDescription)
    {
        Assert.Equal(expectedId, status.AccountStatusId);
        Assert.Equal(expectedCode, status.AccountStatusCode);
        Assert.Equal(expectedDescription, status.Description);
    }

    [Theory]
    [InlineData(AccountStatusConstants.PendingCode)]
    [InlineData(AccountStatusConstants.OpenCode)]
    [InlineData(AccountStatusConstants.DormantCode)]
    [InlineData(AccountStatusConstants.ClosedCode)]
    [InlineData(AccountStatusConstants.CancelledCode)]
    public void AccountStatusCode_HasValidFormat(string code)
    {
        Assert.Matches(@"\A[A-Z]{2}\z", code);
    }

    [Fact]
    public void AccountStatuses_HaveUniqueIdentifiersAndCodes()
    {
        AccountStatus[] statuses =
        {
            AccountStatus.Pending,
            AccountStatus.Open,
            AccountStatus.Dormant,
            AccountStatus.Closed,
            AccountStatus.Cancelled
        };

        Assert.Equal(
            statuses.Length,
            statuses.Select(s => s.AccountStatusId)
                .Distinct()
                .Count());

        Assert.Equal(
            statuses.Length,
            statuses.Select(s => s.AccountStatusCode)
                .Distinct()
                .Count());
    }
}
