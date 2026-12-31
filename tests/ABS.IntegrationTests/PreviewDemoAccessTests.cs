using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using ABS.Api.Security;
using ABS.Application.Interfaces;
using ABS.Application.Models;
using ABS.Application.Services;
using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.IntegrationTests.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ABS.IntegrationTests;

public sealed partial class PreviewDemoAccessTests
{
    private const string PublicPath = "/api/preview/customers/DEMO0001";
    private const string Publication = "Preview:PublishedCustomers:DEMO0001";

    [Fact]
    public async Task Publication_RejectsUnknownNumberEvenWhenConfigured()
    {
        using var factory = new Factory();
        using var client = factory.HttpsClient();
        factory.Configuration["Preview:PublishedCustomers:DEMO9999"] = "42";
        using var response = await client.GetAsync("/api/preview/customers/DEMO9999");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(0, factory.Repository.Calls);
    }

    [Fact]
    public async Task Publication_IsExplicitAndRevocable()
    {
        using var factory = new Factory();
        using var client = factory.HttpsClient();
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(PublicPath)).StatusCode);
        Assert.Equal(0, factory.Repository.Calls);

        factory.Configuration[Publication] = "42";
        using var response = await client.GetAsync(PublicPath);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var dto = await response.Content.ReadFromJsonAsync<CustomerInquiryResult>();
        Assert.Equal("Olivia Parker", dto?.DisplayName);

        factory.Configuration[Publication] = null;
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(PublicPath)).StatusCode);
        Assert.Equal(1, factory.Repository.Calls);
    }

    [Theory]
    [InlineData("43", "Olivia")]
    [InlineData("42", "Different")]
    public async Task Publication_DeniesMismatchedRecord(string id, string firstName)
    {
        using var factory = new Factory();
        using var client = factory.HttpsClient();
        factory.Configuration[Publication] = id;
        factory.Repository.FirstName = firstName;
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(PublicPath)).StatusCode);
    }

    [Fact]
    public async Task OperatorGrant_IsScopedAndRevokedForAnExistingToken()
    {
        using var factory = new Factory();
        using var client = factory.HttpsClient();
        const string grant = "Preview:CustomerAccess:0:";
        factory.Configuration[grant + "Issuer"] = PreviewJwtTestFactory.Issuer;
        factory.Configuration[grant + "Subject"] = "operator";
        factory.Configuration[grant + "CustomerIds:0"] = "42";
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", factory.CreateToken([
                new Claim("sub", "operator"),
                new Claim("permissions", PreviewAuthorization.InquiryPermission)]));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/customers/42")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/customers/43")).StatusCode);
        factory.Configuration[grant + "Subject"] = "another";
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/customers/42")).StatusCode);
        Assert.Equal(1, factory.Repository.Calls);
    }

    [Theory]
    [InlineData("/api/customers")]
    [InlineData("/api/accounts")]
    [InlineData(PublicPath)]
    public async Task Writes_BlockedEvenWithCreationPermission(string path)
    {
        using var factory = new Factory();
        using var client = factory.HttpsClient();
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync(path, null)).StatusCode);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", factory.CreateToken([
                new Claim("sub", "operator"),
                new Claim("permissions", PreviewAuthorization.CreationPermission)]));
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync(path, null)).StatusCode);
        Assert.Equal(0, factory.Repository.Calls);
    }

    [Fact]
    public async Task Inquiry_RejectsBodyAndQueryBeforeLookup()
    {
        using var factory = new Factory();
        using var client = factory.HttpsClient();
        factory.Configuration[Publication] = "42";
        using var request = new HttpRequestMessage(HttpMethod.Get, PublicPath)
        {
            Content = new StringContent("unexpected")
        };
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, (await client.SendAsync(request)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(PublicPath + "?q=x")).StatusCode);
        Assert.Equal(0, factory.Repository.Calls);
    }

    [Fact]
    public async Task PeerLimit_BlocksExcessReadsButLeavesHealthAvailable()
    {
        using var factory = new Factory();
        using var client = factory.HttpsClient();
        for (int i = 0; i < 30; i++)
        {
            using var response = await client.GetAsync(PublicPath);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.GetAsync(PublicPath)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health")).StatusCode);
    }

    private sealed class Factory : PreviewJwtTestFactory
    {
        public StubLinks? Links { get; init; }
        public StubRepository Repository { get; } = new();
        public IConfiguration Configuration => Services.GetRequiredService<IConfiguration>();

        public HttpClient HttpsClient() => CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<ICustomerInquiryRepository>(Repository);
                services.AddScoped<CustomerInquiryService>();
                if (Links is not null)
                    services.AddSingleton<ILinkedAccountRepository>(Links);
            });
        }
    }

    private sealed class StubRepository : ICustomerInquiryRepository
    {
        public bool ReturnOnlyKnownIds { get; set; }
        public int Calls { get; private set; }
        public string FirstName { get; set; } = "Olivia";

        public Task<Customer?> GetByIdAsync(long customerId, CancellationToken cancellationToken)
        {
            Calls++;
            if (ReturnOnlyKnownIds && customerId != 42)
                return Task.FromResult<Customer?>(null);
            var now = DateTimeOffset.UtcNow;
            return Task.FromResult<Customer?>(Customer.ReconstituteIndividual(
                42, "DEMO0001", CustomerTypeConstants.IndividualId, CustomerStatusConstants.ActiveId,
                FirstName, null, "Parker", new DateOnly(1985, 4, 12),
                DateOnly.FromDateTime(now.UtcDateTime), now, now, now));
        }
    }
}
