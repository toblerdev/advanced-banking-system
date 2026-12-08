using ABS.Domain.Constants;
using ABS.Domain.Entities;

namespace ABS.UnitTests;

public class CustomerTypeTests
{
    [Fact]
    public void IndividualConstants_MatchApprovedValues()
    {
        Assert.Equal(1L, CustomerTypeConstants.IndividualId);
        Assert.Equal("IN", CustomerTypeConstants.IndividualCode);
    }

    [Fact]
    public void OrganizationConstants_MatchApprovedValues()
    {
        Assert.Equal(2L, CustomerTypeConstants.OrganizationId);
        Assert.Equal("OR", CustomerTypeConstants.OrganizationCode);
    }

    [Fact]
    public void Individual_HasCorrectReferenceValues()
    {
        Assert.Equal(CustomerTypeConstants.IndividualId, CustomerType.Individual.CustomerTypeId);
        Assert.Equal(CustomerTypeConstants.IndividualCode, CustomerType.Individual.CustomerTypeCode);
        Assert.Equal("Individual", CustomerType.Individual.Description);
    }

    [Fact]
    public void Organization_HasCorrectReferenceValues()
    {
        Assert.Equal(CustomerTypeConstants.OrganizationId, CustomerType.Organization.CustomerTypeId);
        Assert.Equal(CustomerTypeConstants.OrganizationCode, CustomerType.Organization.CustomerTypeCode);
        Assert.Equal("Organization", CustomerType.Organization.Description);
    }

    [Fact]
    public void Individual_IsAssignable()
    {
        Assert.True(CustomerType.Individual.IsAssignable);
    }

    [Fact]
    public void Organization_IsNotAssignable()
    {
        Assert.False(CustomerType.Organization.IsAssignable);
    }

    [Theory]
    [InlineData(CustomerTypeConstants.IndividualCode)]
    [InlineData(CustomerTypeConstants.OrganizationCode)]
    public void CustomerTypeCode_HasValidFormat(string code)
    {
        Assert.Matches(@"\A[A-Z]{2}\z", code);
    }

    [Fact]
    public void CustomerTypes_HaveUniqueIdentifiersAndCodes()
    {
        Assert.NotEqual(
            CustomerType.Individual.CustomerTypeId,
            CustomerType.Organization.CustomerTypeId);

        Assert.NotEqual(
            CustomerType.Individual.CustomerTypeCode,
            CustomerType.Organization.CustomerTypeCode);
    }
}
