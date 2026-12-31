using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using ABS.Api.Security;
using ABS.Application.Interfaces;
using ABS.Application.Models;
using ABS.IntegrationTests.Security;

namespace ABS.IntegrationTests;

public sealed partial class PreviewDemoAccessTests
{
    private const string AccountPath = "/api/customers/42/accounts";

    private static void GrantCustomer(Factory factory, HttpClient client, bool accounts)
    {
        const string grant = "Preview:CustomerAccess:0:";
        factory.Configuration[grant + "Issuer"] = PreviewJwtTestFactory.Issuer;
        factory.Configuration[grant + "Subject"] = "reader";
        factory.Configuration[grant + "CustomerIds:0"] = "42";
        string permissions = PreviewAuthorization.InquiryPermission;
        if (accounts)
            permissions += " " + PreviewAuthorization.AccountInquiryPermission;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", factory.CreateToken([
                new Claim("sub", "reader"), new Claim("scope", permissions)]));
    }

    [Fact]
    public async Task Detail_ReturnsMinimizedJsonAndHidesMissingRecords()
    {
        using var factory = new Factory();
        using var client = factory.HttpsClient();
        GrantCustomer(factory, client, false);
        var json = await client.GetFromJsonAsync<JsonElement>("/api/customers/42");
        Assert.Equal(4, json.EnumerateObject().Count());
        Assert.Equal(42L, json.GetProperty("customerId").GetInt64());
        Assert.Equal("DEMO0001", json.GetProperty("customerNumber").GetString());
        Assert.Equal("Olivia Parker", json.GetProperty("displayName").GetString());
        Assert.Equal(2L, json.GetProperty("customerStatusId").GetInt64());

        factory.Repository.ReturnOnlyKnownIds = true;
        factory.Configuration["Preview:CustomerAccess:0:CustomerIds:0"] = "43";
        using var missing = await client.GetAsync("/api/customers/43");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal("", await missing.Content.ReadAsStringAsync());
        Assert.Equal(2, factory.Repository.Calls);
    }

    [Fact]
    public async Task LinkedAccounts_RequiresBothPermissionsAndCustomerScope()
    {
        using var factory = new Factory();
        using var client = factory.HttpsClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(AccountPath)).StatusCode);
        GrantCustomer(factory, client, false);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(AccountPath)).StatusCode);
        GrantCustomer(factory, client, true);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/customers/0/accounts")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/customers/43/accounts")).StatusCode);
        Assert.Equal(0, factory.Repository.Calls);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync(AccountPath)).StatusCode);
    }

    [Fact]
    public async Task LinkedAccounts_ReturnsEmptyOrCustomerOwnershipWithExactMoney()
    {
        var links = new StubLinks();
        using var factory = new Factory { Links = links };
        using var client = factory.HttpsClient();
        GrantCustomer(factory, client, true);
        Assert.Equal("[]", await client.GetStringAsync(AccountPath));
        links.Visible = true;
        var results = await client.GetFromJsonAsync<LinkedAccountResult[]>(AccountPath);
        var link = Assert.Single(results!);
        Assert.Equal("PRIMARY_OWNER", link.RoleCode);
        Assert.True(link.IsPrimaryOwner);
        Assert.False(link.IsJointOwner);
        Assert.Equal("0.00", link.Account.CurrentBalance);

    }

    [Fact]
    public async Task PublicAccounts_RequiresCustomerAndSeparateAccountPublication()
    {
        using var factory = new Factory { Links = new StubLinks { Visible = true } };
        using var client = factory.HttpsClient();
        var config = factory.Configuration;
        const string path = PublicPath + "/accounts";
        const string key = "Preview:PublishedAccounts:9000000001";
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(path)).StatusCode);
        config[Publication] = "42";
        Assert.Equal("[]", await client.GetStringAsync(path));
        config[key] = "8";
        Assert.Equal("[]", await client.GetStringAsync(path));
        config[key] = "7";
        Assert.Single((await client.GetFromJsonAsync<LinkedAccountResult[]>(path))!);
        config[key] = null;
        Assert.Equal("[]", await client.GetStringAsync(path));
    }

    private sealed class StubLinks : ILinkedAccountRepository
    {
        public bool Visible { get; set; }

        public Task<IReadOnlyList<LinkedAccountResult>> GetLinkedAccountsAsync(
            long customerId, string customerNumber, CancellationToken cancellationToken)
        {
            Assert.Equal(42L, customerId);
            Assert.Equal("DEMO0001", customerNumber);
            var account = new AccountInquiryResult(
                7, "9000000001", "DEMO_CHECKING", "Checking", "OP", "0.00", "USD");
            return Task.FromResult<IReadOnlyList<LinkedAccountResult>>(
                Visible ? [new(account, "PRIMARY_OWNER", true, false)] : []);
        }
    }
}
