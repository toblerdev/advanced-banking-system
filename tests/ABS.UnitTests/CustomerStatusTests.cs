using ABS.Domain.Constants;
using ABS.Domain.Entities;
using Xunit;

namespace ABS.UnitTests;

public class CustomerStatusTests
{
    [Theory]
    [InlineData(1L, "PE",
        CustomerStatusConstants.PendingId,
        CustomerStatusConstants.PendingCode)]
    [InlineData(2L, "AC",
        CustomerStatusConstants.ActiveId,
        CustomerStatusConstants.ActiveCode)]
    [InlineData(3L, "IA",
        CustomerStatusConstants.InactiveId,
        CustomerStatusConstants.InactiveCode)]
    [InlineData(4L, "DE",
        CustomerStatusConstants.DeceasedId,
        CustomerStatusConstants.DeceasedCode)]
    public void CustomerStatusConstants_MatchApprovedValues(
        long expectedId,
        string expectedCode,
        long actualId,
        string actualCode)
    {
        Assert.Equal(expectedId, actualId);
        Assert.Equal(expectedCode, actualCode);
    }

    public static TheoryData<CustomerStatus, long, string, string>
        CustomerStatusReferenceData => new()
    {
        {
            CustomerStatus.Pending,
            CustomerStatusConstants.PendingId,
            CustomerStatusConstants.PendingCode,
            "Pending"
        },
        {
            CustomerStatus.Active,
            CustomerStatusConstants.ActiveId,
            CustomerStatusConstants.ActiveCode,
            "Active"
        },
        {
            CustomerStatus.Inactive,
            CustomerStatusConstants.InactiveId,
            CustomerStatusConstants.InactiveCode,
            "Inactive"
        },
        {
            CustomerStatus.Deceased,
            CustomerStatusConstants.DeceasedId,
            CustomerStatusConstants.DeceasedCode,
            "Deceased"
        }
    };

    [Theory]
    [MemberData(nameof(CustomerStatusReferenceData))]
    public void CustomerStatus_HasCorrectReferenceValues(
        CustomerStatus status,
        long expectedId,
        string expectedCode,
        string expectedDescription)
    {
        Assert.Equal(expectedId, status.CustomerStatusId);
        Assert.Equal(expectedCode, status.CustomerStatusCode);
        Assert.Equal(expectedDescription, status.Description);
    }

    [Theory]
    [InlineData(CustomerStatusConstants.PendingCode)]
    [InlineData(CustomerStatusConstants.ActiveCode)]
    [InlineData(CustomerStatusConstants.InactiveCode)]
    [InlineData(CustomerStatusConstants.DeceasedCode)]
    public void CustomerStatusCode_HasValidFormat(string code)
    {
        Assert.Matches(@"\A[A-Z]{2}\z", code);
    }

    [Fact]
    public void CustomerStatuses_HaveUniqueIdentifiersAndCodes()
    {
        CustomerStatus[] statuses =
        {
            CustomerStatus.Pending,
            CustomerStatus.Active,
            CustomerStatus.Inactive,
            CustomerStatus.Deceased
        };

        Assert.Equal(
            statuses.Length,
            statuses.Select(s => s.CustomerStatusId)
                .Distinct()
                .Count());

        Assert.Equal(
            statuses.Length,
            statuses.Select(s => s.CustomerStatusCode)
                .Distinct()
                .Count());
    }
}
