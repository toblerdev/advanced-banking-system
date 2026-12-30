using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using ABS.Api.Security;
using ABS.IntegrationTests.Security;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ABS.IntegrationTests;

public sealed class PreviewCustomerInquiryEndpointTests
    : IClassFixture<PreviewJwtTestFactory>
{
    private readonly PreviewJwtTestFactory _factory;
    private readonly HttpClient _client;

    public PreviewCustomerInquiryEndpointTests(
        PreviewJwtTestFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });
    }

    [Fact]
    public async Task AnonymousInquiry_ReturnsUnauthorized()
    {
        using var response =
            await _client.GetAsync("/api/customers/1");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task InvalidJwt_ReturnsUnauthorized()
    {
        using var response = await GetWithToken(
            "invalid.jwt.token", 1);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task MissingInquiryPermission_ReturnsForbidden()
    {
        string token = _factory.CreateToken(
        [
            new Claim("sub", "preview-operator")
        ]);

        using var response = await GetWithToken(token, 1);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task CreationPermission_DoesNotGrantInquiry()
    {
        string token = _factory.CreateToken(
        [
            new Claim("sub", "preview-operator"),
            new Claim(
                "permissions",
                PreviewAuthorization.CreationPermission)
        ]);

        using var response = await GetWithToken(token, 1);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task MissingSubject_ReturnsForbidden()
    {
        string token = _factory.CreateToken(
        [
            new Claim(
                "permissions",
                PreviewAuthorization.InquiryPermission)
        ]);

        using var response = await GetWithToken(token, 1);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task InvalidCustomerId_ReturnsBadRequest(long id)
    {
        string token = AuthorizedToken();

        using var response = await GetWithToken(token, id);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task MissingDatabaseConfiguration_ReturnsServiceUnavailable()
    {
        string token = AuthorizedToken();

        using var response = await GetWithToken(token, 1);

        Assert.Equal(
            HttpStatusCode.ServiceUnavailable,
            response.StatusCode);
    }

    private string AuthorizedToken() =>
        _factory.CreateToken(
        [
            new Claim("sub", "preview-operator"),
            new Claim(
                "permissions",
                PreviewAuthorization.InquiryPermission)
        ]);

    private async Task<HttpResponseMessage> GetWithToken(
        string token,
        long customerId)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/customers/{customerId}");

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return await _client.SendAsync(request);
    }
}
