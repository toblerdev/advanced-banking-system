using System.Net;
using System.Security;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit.Sdk;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ABS.IntegrationTests;

public class HealthEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    private readonly WebApplicationFactory<Program> _factory;

    public HealthEndpointTests(
        WebApplicationFactory<Program> factory)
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
    public async Task GetHealth_ReturnsOk()
    {
        // Act
        var response = await _client.GetAsync("/health");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetHealth_ReturnsHealthyBody()
    {
        // Act
        var response = await _client.GetAsync("/health");
        var body = await response.Content.ReadAsStringAsync();

        // Assert
        Assert.Equal("Healthy", body);
    }

    [Fact]
    public async Task GetHealth_ReturnsPlainTextContentType()
    {
        // Act
        var response = await _client.GetAsync("/health");

        // Assert
        Assert.Equal(
            "text/plain",
            response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task GetHealth_ReturnsNoCacheHeaders()
    {
        // Act
        var response = await _client.GetAsync("/health");

        // Assert
        var cacheControl = response.Headers.CacheControl;

        Assert.NotNull(cacheControl);
        Assert.True(cacheControl.NoStore);
        Assert.True(cacheControl.NoCache);
    }

    [Fact]
    public async Task GetHealth_UnhealthySystem_ReturnsServiceUnavailable()
    {
        // Arrange
        using var unhealthyFactory = _factory.WithWebHostBuilder(
            builder =>
            {
                builder.ConfigureTestServices(services =>
                {
                    services.AddHealthChecks()
                        .AddCheck(
                            "simulated-failure",
                            () => HealthCheckResult.Unhealthy(
                                "Simulated dependency failure"));
                });
            });

        using var client = unhealthyFactory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });

        // Act
        var response = await client.GetAsync("/health");

        // Assert
        Assert.Equal(
            HttpStatusCode.ServiceUnavailable,
            response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal("Unhealthy", body);
    }
}