using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace ABS.Api.Security;

public static class PreviewJwtConfiguration
{
    public static void Configure(
        JwtBearerOptions options,
        IConfiguration configuration)
    {
        options.IncludeErrorDetails = false;
        string? authority = configuration["Authentication:Authority"];
        string? audience = configuration["Authentication:Audience"];

        if (string.IsNullOrWhiteSpace(authority) ||
            string.IsNullOrWhiteSpace(audience) ||
            !Uri.TryCreate(authority, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps)
        {
            // An unconfigured provider must reject every bearer token.
            // Never fall back to caller-supplied issuer or signing keys.
            options.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    context.Fail(
                        "Preview identity provider is not configured.");
                    return Task.CompletedTask;
                }
            };

            return;
        }

        options.SaveToken = false;
        options.Authority = authority;
        options.Audience = audience;
        options.RequireHttpsMetadata = true;

        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                RequireExpirationTime = true,
                ValidateIssuerSigningKey = true,
                RequireSignedTokens = true,
                ClockSkew = TimeSpan.FromMinutes(1)
            };
    }
}
