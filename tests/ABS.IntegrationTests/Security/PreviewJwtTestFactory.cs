using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace ABS.IntegrationTests.Security;

public class PreviewJwtTestFactory : WebApplicationFactory<Program>
{
    public const string Issuer = "https://test-identity.example";
    public const string Audience = "abs-preview-tests";

    private readonly byte[] _signingKey =
        RandomNumberGenerator.GetBytes(32);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IPostConfigureOptions<JwtBearerOptions>>();

            services.PostConfigure<JwtBearerOptions>(
                JwtBearerDefaults.AuthenticationScheme,
                options =>
                {
                    options.SaveToken = true;
                    options.Authority = null;
                    options.ConfigurationManager = null;
                    options.Events = new JwtBearerEvents();

                    options.TokenValidationParameters =
                        new TokenValidationParameters
                        {
                            ValidateIssuer = true,
                            ValidIssuer = Issuer,
                            ValidateAudience = true,
                            ValidAudience = Audience,
                            ValidateLifetime = true,
                            RequireExpirationTime = true,
                            ValidateIssuerSigningKey = true,
                            RequireSignedTokens = true,
                            IssuerSigningKey =
                                new SymmetricSecurityKey(_signingKey),
                            ClockSkew = TimeSpan.Zero
                        };
                });
        });
    }

    public string CreateToken(
        IEnumerable<Claim>? claims = null,
        string? issuer = null,
        string? audience = null,
        DateTime? expires = null,
        byte[]? signingKey = null)
    {
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(signingKey ?? _signingKey),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: issuer ?? Issuer,
            audience: audience ?? Audience,
            claims: claims,
            notBefore: DateTime.UtcNow.AddMinutes(-1),
            expires: expires ?? DateTime.UtcNow.AddMinutes(15),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
