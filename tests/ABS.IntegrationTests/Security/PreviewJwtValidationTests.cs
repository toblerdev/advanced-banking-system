using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using ABS.IntegrationTests.Security;

namespace ABS.IntegrationTests;

public sealed class PreviewJwtValidationTests
    : IClassFixture<PreviewJwtTestFactory>
{
    private readonly PreviewJwtTestFactory _factory;
    private readonly HttpClient _client;

    public PreviewJwtValidationTests(PreviewJwtTestFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient(
            new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });
    }

    [Fact]
    public async Task ValidJwt_Authenticates_ButAccountEndpointRemainsForbidden()
    {
        string token = _factory.CreateToken(
            new[] { new Claim(ClaimTypes.NameIdentifier, "101") });

        using var response = await GetWithToken(token);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task InvalidSignature_ReturnsUnauthorized()
    {
        string token = _factory.CreateToken(
            signingKey: RandomNumberGenerator.GetBytes(32));

        using var response = await GetWithToken(token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task InvalidIssuer_ReturnsUnauthorized()
    {
        string token = _factory.CreateToken(
            issuer: "https://untrusted-identity.example");

        using var response = await GetWithToken(token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task InvalidAudience_ReturnsUnauthorized()
    {
        string token = _factory.CreateToken(
            audience: "another-application");

        using var response = await GetWithToken(token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ExpiredJwt_ReturnsUnauthorized()
    {
        string token = _factory.CreateToken(
            expires: DateTime.UtcNow.AddSeconds(-5));

        using var response = await GetWithToken(token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<HttpResponseMessage> GetWithToken(string token)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "/api/accounts");

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return await _client.SendAsync(request);
    }
}
