using System.Security.Claims;
using ABS.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace ABS.IntegrationTests;

public sealed class PreviewAuthorizationPolicyTests
{
    private readonly IAuthorizationService _authorization;

    public PreviewAuthorizationPolicyTests()
    {
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddAuthorization(PreviewAuthorization.Configure);

        _authorization = services.BuildServiceProvider()
            .GetRequiredService<IAuthorizationService>();
    }

    [Theory]
    [InlineData(
        PreviewAuthorization.InquiryPolicy,
        PreviewAuthorization.InquiryPermission)]
    [InlineData(
        PreviewAuthorization.CreationPolicy,
        PreviewAuthorization.CreationPermission)]
    public async Task RequiredPermission_AllowsAuthorizedIdentity(
        string policy,
        string permission)
    {
        var user = CreateUser(
            new Claim("permissions", permission));

        var result = await _authorization.AuthorizeAsync(
            user,
            resource: null,
            policyName: policy);

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData(PreviewAuthorization.InquiryPolicy)]
    [InlineData(PreviewAuthorization.CreationPolicy)]
    public async Task MissingPermission_DeniesAuthenticatedIdentity(
        string policy)
    {
        var user = CreateUser();

        var result = await _authorization.AuthorizeAsync(
            user,
            resource: null,
            policyName: policy);

        Assert.False(result.Succeeded);
    }

    [Theory]
    [InlineData(PreviewAuthorization.InquiryPolicy)]
    [InlineData(PreviewAuthorization.CreationPolicy)]
    public async Task UnauthenticatedIdentity_IsDenied(
        string policy)
    {
        var user = new ClaimsPrincipal(
            new ClaimsIdentity(
                new[]
                {
                    new Claim(
                        "permissions",
                        PreviewAuthorization.InquiryPermission),
                    new Claim(
                        "permissions",
                        PreviewAuthorization.CreationPermission)
                }));

        var result = await _authorization.AuthorizeAsync(
            user,
            resource: null,
            policyName: policy);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task InquiryPermission_DoesNotGrantCreation()
    {
        var user = CreateUser(
            new Claim(
                "permissions",
                PreviewAuthorization.InquiryPermission));

        var result = await _authorization.AuthorizeAsync(
            user,
            resource: null,
            policyName: PreviewAuthorization.CreationPolicy);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task CreationPermission_DoesNotGrantInquiry()
    {
        var user = CreateUser(
            new Claim(
                "permissions",
                PreviewAuthorization.CreationPermission));

        var result = await _authorization.AuthorizeAsync(
            user,
            resource: null,
            policyName: PreviewAuthorization.InquiryPolicy);

        Assert.False(result.Succeeded);
    }

    private static ClaimsPrincipal CreateUser(params Claim[] claims)
    {
        var identity = new ClaimsIdentity(
            claims,
            authenticationType: "TestJwt");

        return new ClaimsPrincipal(identity);
    }
}
