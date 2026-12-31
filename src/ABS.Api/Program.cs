using Microsoft.AspNetCore.Authentication;
using ABS.Api.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using ABS.Application.Services;
using Microsoft.AspNetCore.Http.HttpResults;
using ABS.Api.DTOS;
using ABS.Application.Interfaces;
using ABS.Infrastructure.Repositories;
using ABS.Infrastructure;
using System.Security.Claims;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;

var builder = WebApplication.CreateBuilder(args);

// Do not log raw request targets or bearer validation exceptions in the preview.
builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);
builder.Logging.AddFilter("Microsoft.AspNetCore.Authentication.JwtBearer", LogLevel.None);
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestLineSize = 2048;
    options.Limits.MaxRequestHeadersTotalSize = 16384;
    options.Limits.MaxRequestBodySize = 0;
});

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddScoped<IAccountRepository, InMemoryAccountRepository>();
builder.Services.AddScoped<AccountsService>();
builder.Services.AddHealthChecks();
builder.Services.AddPreviewLimits();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
        PreviewJwtConfiguration.Configure(options, builder.Configuration));

builder.Services.AddAuthorization(PreviewAuthorization.Configure);

builder.Services.AddPreviewCustomerScope(builder.Configuration);
builder.Services.AddSingleton(new PreviewCreationGate(builder.Configuration));

// Customer inquiry persistence is enabled only when PostgreSQL
// is explicitly configured. No in-memory fallback is permitted.
string? bankingConnectionString =
    builder.Configuration.GetConnectionString("Banking");

if (!string.IsNullOrWhiteSpace(bankingConnectionString))
{
    builder.Services.AddBankingPersistence(bankingConnectionString);
    builder.Services.AddScoped<
        ICustomerInquiryRepository,
        EfCoreCustomerInquiryRepository>();
    builder.Services.AddScoped<CustomerInquiryService>();
}


var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UsePreviewLimits();
app.UseAuthentication();
app.UseAuthorization();

app.MapPublishedCustomer();

app.MapGet("/health",
    async (HealthCheckService healthCheckService, HttpContext httpContext) =>
    {
        var report = await healthCheckService.CheckHealthAsync();

        var statusCode = report.Status == HealthStatus.Unhealthy
            ? StatusCodes.Status503ServiceUnavailable
            : StatusCodes.Status200OK;

        httpContext.Response.Headers.CacheControl = "no-store, no-cache";

        return Results.Text(
            report.Status.ToString(),
            contentType: "text/plain",
            statusCode: statusCode
        );
    }
)
.AllowAnonymous()
.WithName("GetHealth")
.WithTags("Health")
.WithSummary("Retrieve the current system health status")
.Produces<string>(StatusCodes.Status200OK, "text/plain")
.Produces<string>(StatusCodes.Status503ServiceUnavailable, "text/plain");

// ABS-171: Restricted, synthetic-only customer inquiry.
// JWT authentication and the inquiry permission are mandatory.
// Customer scope and dataset authorization are enforced downstream.
app.MapGet("/api/customers/{id:long}",
    async (
        long id,
        ClaimsPrincipal user,
        HttpContext httpContext,
        IServiceProvider services,
        CancellationToken cancellationToken) =>
    {
        if (id <= 0)
        {
            return Results.BadRequest();
        }

        string? subject = user.FindFirst("sub")?.Value
            ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        var authentication = await httpContext.AuthenticateAsync(
            JwtBearerDefaults.AuthenticationScheme);

        string? issuer = authentication.Succeeded
            ? authentication.Principal?.FindFirst("iss")?.Value
            : null;

        if (string.IsNullOrWhiteSpace(issuer) ||
            string.IsNullOrWhiteSpace(subject))
        {
            return Results.Forbid();
        }

        string operatorIdentity = $"{issuer}|{subject}";

        var inquiryService =
            services.GetService<CustomerInquiryService>();

        if (inquiryService is null)
        {
            return Results.StatusCode(
                StatusCodes.Status503ServiceUnavailable);
        }

        var customer = await inquiryService.GetByIdAsync(
            operatorIdentity,
            id,
            cancellationToken);

        return customer is null
            ? Results.NotFound()
            : Results.Ok(customer);
    })
    .RequireAuthorization(PreviewAuthorization.InquiryPolicy)
    .WithName("GetPreviewCustomerById")
    .WithTags("Customers")
    .Produces(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status400BadRequest)
    .Produces(StatusCodes.Status401Unauthorized)
    .Produces(StatusCodes.Status403Forbidden)
    .Produces(StatusCodes.Status404NotFound)
    .Produces(StatusCodes.Status503ServiceUnavailable);

// ABS-171: Account inquiries are disabled until controlled
// demo authorization and account-scope enforcement are available.
// These endpoints must not access repositories or expose account data.

app.MapGet("/api/accounts",
    () => Results.StatusCode(StatusCodes.Status403Forbidden))
.WithName("GetAllAccounts")
.WithTags("Accounts");

app.MapGet("/api/accounts/{id:long}",
    (long id) => Results.StatusCode(StatusCodes.Status403Forbidden))
.WithName("GetAccountById")
.WithTags("Accounts");

app.MapGet("/api/accounts/total-balance",
    () => Results.StatusCode(StatusCodes.Status403Forbidden))
.WithName("GetTotalBalanceByAccountType")
.WithTags("Accounts");

app.Run();

public partial class Program { }
