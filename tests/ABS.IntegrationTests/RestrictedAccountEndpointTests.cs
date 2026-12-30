using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ABS.IntegrationTests;

public sealed class RestrictedAccountEndpointTests
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public RestrictedAccountEndpointTests(
        WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });
    }

    [Theory]
    [InlineData("/api/accounts")]
    [InlineData("/api/accounts/1001")]
    [InlineData("/api/accounts/1002")]
    [InlineData("/api/accounts/999999")]
    [InlineData("/api/accounts/total-balance?accountType=Checking")]
    [InlineData("/api/accounts/total-balance?accountType=Savings")]
    public async Task AccountInquiry_WithoutAuthentication_ReturnsUnauthorized(
        string path)
    {
        using var response = await _client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        string body = await response.Content.ReadAsStringAsync();

        Assert.DoesNotContain(
            "accountId",
            body,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "balance",
            body,
            StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("/api/accounts")]
    [InlineData("/api/accounts/1001")]
    [InlineData("/api/accounts/total-balance?accountType=Checking")]
    public async Task AccountInquiry_WithMalformedBearerToken_ReturnsUnauthorized(
        string path)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);

        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                "not-a-valid-jwt");

        using var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task HealthEndpoint_WithoutAuthentication_RemainsAccessible()
    {
        using var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }
}
