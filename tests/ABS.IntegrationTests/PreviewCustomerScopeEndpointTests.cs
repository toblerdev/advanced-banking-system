using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using ABS.Api.Security;
using ABS.Application.Interfaces;
using ABS.Application.Services;
using ABS.Domain.Constants;
using ABS.Domain.Entities;
using ABS.IntegrationTests.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ABS.IntegrationTests;

public sealed class PreviewCustomerScopeEndpointTests
{
    [Fact]
    public async Task AuthorizedOperator_UsesIssuerQualifiedIdentity()
    {
        using var factory = new ScopeTestFactory();
        using var client = CreateClient(factory);

        string token = factory.CreateToken(
        [
            new Claim("sub", "operator-a"),
            new Claim("permissions", PreviewAuthorization.InquiryPermission)
        ]);

        using var response = await GetAsync(client, token, 1001);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            $"{PreviewJwtTestFactory.Issuer}|operator-a",
            factory.Scope.LastOperatorIdentity);
        Assert.Equal(1, factory.Repository.CallCount);
    }

    [Fact]
    public async Task CrossCustomerInquiry_ReturnsNotFoundWithoutRepositoryAccess()
    {
        using var factory = new ScopeTestFactory();
        using var client = CreateClient(factory);

        string token = factory.CreateToken(
        [
            new Claim("sub", "operator-b"),
            new Claim("permissions", PreviewAuthorization.InquiryPermission)
        ]);

        using var response = await GetAsync(client, token, 1001);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(0, factory.Repository.CallCount);
    }

    private static HttpClient CreateClient(ScopeTestFactory factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });

    private static async Task<HttpResponseMessage> GetAsync(
        HttpClient client,
        string token,
        long customerId)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/customers/{customerId}");

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return await client.SendAsync(request);
    }

    private sealed class ScopeTestFactory : PreviewJwtTestFactory
    {
        public RecordingScope Scope { get; } = new();
        public RecordingRepository Repository { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICustomerAccessScope>();
                services.AddSingleton<ICustomerAccessScope>(Scope);

                services.RemoveAll<ICustomerInquiryRepository>();
                services.AddSingleton<ICustomerInquiryRepository>(Repository);

                services.AddScoped<CustomerInquiryService>();
            });
        }
    }

    private sealed class RecordingScope : ICustomerAccessScope
    {
        public string? LastOperatorIdentity { get; private set; }

        public Task<bool> CanReadCustomerAsync(
            string operatorSubject,
            long customerId,
            CancellationToken cancellationToken = default)
        {
            LastOperatorIdentity = operatorSubject;

            return Task.FromResult(
                operatorSubject ==
                    $"{PreviewJwtTestFactory.Issuer}|operator-a" &&
                customerId == 1001);
        }
    }

    private sealed class RecordingRepository : ICustomerInquiryRepository
    {
        public int CallCount { get; private set; }

        public Task<Customer?> GetByIdAsync(
            long customerId,
            CancellationToken cancellationToken = default)
        {
            CallCount++;

            if (customerId != 1001)
            {
                return Task.FromResult<Customer?>(null);
            }

            var timestamp = new DateTimeOffset(
                2026, 12, 30, 0, 0, 0, TimeSpan.Zero);

            Customer customer = Customer.ReconstituteIndividual(
                1001,
                "DEMO0001",
                CustomerTypeConstants.IndividualId,
                CustomerStatusConstants.ActiveId,
                "Olivia",
                null,
                "Parker",
                new DateOnly(1985, 4, 12),
                new DateOnly(2026, 12, 30),
                timestamp,
                timestamp,
                timestamp);

            return Task.FromResult<Customer?>(customer);
        }
    }
}
