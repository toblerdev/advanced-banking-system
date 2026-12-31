using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace ABS.Api.Security;

public static class PreviewAuthorization
{
    public const string InquiryPolicy = "PreviewCustomerInquiry";
    public const string AccountInquiryPolicy = "PreviewLinkedAccounts";
    public const string AccountInquiryPermission = "abs:account:read";
    public const string CreationPolicy = "PreviewCustomerCreation";

    public const string InquiryPermission = "abs:customer:read";
    public const string CreationPermission = "abs:customer:create";

    public static void Configure(AuthorizationOptions options)
    {
        options.AddPolicy(InquiryPolicy, policy =>
        {
            policy.RequireAuthenticatedUser();
            policy.RequireAssertion(context =>
                HasPermission(context.User, InquiryPermission));
        });

        options.AddPolicy(AccountInquiryPolicy, policy =>
        {
            policy.RequireAuthenticatedUser();
            policy.RequireAssertion(context =>
                HasPermission(context.User, AccountInquiryPermission));
        });

        options.AddPolicy(CreationPolicy, policy =>
        {
            policy.RequireAuthenticatedUser();
            policy.RequireAssertion(context =>
                HasPermission(context.User, CreationPermission));
        });

        options.FallbackPolicy =
            new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
    }

    public static async Task<string?> OperatorIdentityAsync(HttpContext context)
    {
        var authentication = await context.AuthenticateAsync(JwtBearerDefaults.AuthenticationScheme);
        if (!authentication.Succeeded)
            return null;

        var user = authentication.Principal;
        var subject = user.FindFirst("sub")?.Value ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var issuer = user.FindFirst("iss")?.Value;
        return string.IsNullOrWhiteSpace(issuer) || string.IsNullOrWhiteSpace(subject)
            ? null
            : $"{issuer}|{subject}";
    }

    private static bool HasPermission(
        ClaimsPrincipal user,
        string permission)
    {
        return user.FindAll("permissions")
            .Concat(user.FindAll("permission"))
            .Concat(user.FindAll("scope"))
            .SelectMany(claim => claim.Value.Split(
                ' ',
                StringSplitOptions.RemoveEmptyEntries))
            .Contains(permission, StringComparer.Ordinal);
    }
}
