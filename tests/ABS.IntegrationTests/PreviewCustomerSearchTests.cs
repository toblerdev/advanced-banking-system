using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using ABS.Api.Security;
using ABS.Application.Models;
using ABS.IntegrationTests.Security;

namespace ABS.IntegrationTests;

public sealed partial class PreviewDemoAccessTests
{
    private const string Search = "/api/preview/customers";
    private const string OperatorSearch = "/api/customers";

    [Theory]
    [InlineData("oLiV")]
    [InlineData("Parker")]
    [InlineData("Olivia%20Parker")]
    [InlineData("42")]
    [InlineData("demo0001")]
    public async Task Search_OnlyReturnsPublishedFixture(string query)
    {
        using var factory = new Factory();
        using var client = factory.HttpsClient();
        var path = $"{Search}?q={query}";
        Assert.Equal("[]", await client.GetStringAsync(path));
        Assert.Equal(0, factory.Repository.Calls);

        factory.Configuration[Publication] = "42";
        using var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var results = await response.Content.ReadFromJsonAsync<CustomerInquiryResult[]>();
        Assert.Equal("DEMO0001", Assert.Single(results!).CustomerNumber);

        factory.Repository.FirstName = "Changed";
        Assert.Equal("[]", await client.GetStringAsync(path));
        factory.Configuration[Publication] = null;
        Assert.Equal("[]", await client.GetStringAsync(path));
        Assert.Equal(2, factory.Repository.Calls);
    }

    [Theory]
    [InlineData("")]
    [InlineData("?q=")]
    [InlineData("?q=%20")]
    [InlineData("?q=A")]
    [InlineData("?q=-1")]
    [InlineData("?q=0")]
    [InlineData("?q=9223372036854775808")]
    [InlineData("?q=DEMO01")]
    [InlineData("?q=ol%0A")]
    [InlineData("?q=ol&q=iv")]
    [InlineData("?q=ol&extra=1")]
    [InlineData("?q=aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public async Task Search_RejectsInvalidQueriesBeforeLookup(string suffix)
    {
        using var factory = new Factory();
        using var client = factory.HttpsClient();
        factory.Configuration[Publication] = "42";
        using var response = await client.GetAsync(Search + suffix);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, factory.Repository.Calls);
    }

    [Fact]
    public async Task OperatorSearch_RequiresPermissionAndCurrentGrant()
    {
        using var factory = new Factory();
        using var client = factory.HttpsClient();
        const string path = OperatorSearch + "?q=Parker";
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(path)).StatusCode);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", factory.CreateToken([new Claim("sub", "operator")]));
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(path)).StatusCode);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", factory.CreateToken([
                new Claim("sub", "operator"),
                new Claim("permissions", PreviewAuthorization.InquiryPermission)]));
        factory.Configuration[Publication] = "42";
        Assert.Equal("[]", await client.GetStringAsync(path));
        const string grant = "Preview:CustomerAccess:0:";
        factory.Configuration[grant + "Issuer"] = PreviewJwtTestFactory.Issuer;
        factory.Configuration[grant + "Subject"] = "operator";
        factory.Configuration[grant + "CustomerIds:0"] = "42";
        Assert.Equal("[]", await client.GetStringAsync(OperatorSearch + "?q=43"));
        Assert.Equal(0, factory.Repository.Calls);
        foreach (var query in new[] { "Parker", "42", "DEMO0001" })
        {
            var results = await client.GetFromJsonAsync<CustomerInquiryResult[]>(
                OperatorSearch + "?q=" + query);
            Assert.Equal(42L, Assert.Single(results!).CustomerId);
        }
        Assert.Equal("[]", await client.GetStringAsync(OperatorSearch + "?q=NoMatch"));
        factory.Configuration[grant + "Subject"] = "different";
        Assert.Equal("[]", await client.GetStringAsync(path));
    }

    [Fact]
    public async Task Search_BoundsOperatorLookupsToTen()
    {
        using var factory = new Factory();
        using var client = factory.HttpsClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", factory.CreateToken([
                new Claim("sub", "operator"),
                new Claim("permissions", PreviewAuthorization.InquiryPermission)]));
        const string grant = "Preview:CustomerAccess:0:";
        factory.Configuration[grant + "Issuer"] = PreviewJwtTestFactory.Issuer;
        factory.Configuration[grant + "Subject"] = "operator";
        factory.Repository.ReturnOnlyKnownIds = true;
        for (int index = 0; index < 12; index++)
            factory.Configuration[grant + "CustomerIds:" + index] = (42 + index).ToString();

        var results = await client.GetFromJsonAsync<CustomerInquiryResult[]>(OperatorSearch + "?q=Ol");
        Assert.Single(results!);
        Assert.Equal(10, factory.Repository.Calls);
    }
}
