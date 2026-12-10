using ABS.Application.Services;
using Microsoft.AspNetCore.Http.HttpResults;
using ABS.Api.DTOS;
using ABS.Application.Interfaces;
using ABS.Infrastructure.Repositories;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddSingleton<IAccountRepository, InMemoryAccountRepository>();
builder.Services.AddSingleton<AccountsService>();
builder.Services.AddHealthChecks();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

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
.WithName("GetHealth")
.WithTags("Health")
.WithSummary("Retrieve the current system health status")
.Produces<string>(StatusCodes.Status200OK, "text/plain")
.Produces<string>(StatusCodes.Status503ServiceUnavailable, "text/plain");

app.MapGet("/api/accounts", (AccountsService service) =>
{
    var accounts = service.GetAllAccounts();

    var response = accounts
        .Select(account => new AccountResponseDTO(
            account.AccountId,
            account.AccountType,
            account.Balance))
        .ToList();

    return TypedResults.Ok(response);
})
.WithName("GetAllAccounts")
.WithTags("Accounts")
.WithSummary("Retrieve all bank accounts");

app.MapGet(
    "/api/accounts/{id:long}",
    Results<Ok<AccountResponseDTO>, NotFound<string>>
    (long id, AccountsService service) =>
    {
        var account = service.GetAccountById(id);

        if (account is null)
        {
            return TypedResults.NotFound(
                $"Account with ID {id} not found.");
        }

        var response = new AccountResponseDTO(
            account.AccountId,
            account.AccountType,
            account.Balance);

        return TypedResults.Ok(response);
    })
.WithName("GetAccountById")
.WithTags("Accounts")
.WithSummary("Retrieve a bank account by its ID");

app.MapGet("/api/accounts/total-balance",
    Results<Ok<AccountTotalBalanceDTO>, BadRequest<string>>
    (string accountType, AccountsService accountsService) =>
    {
        try
        {
            var totalBalance = accountsService
            .GetTotalBalanceByAccountType(accountType);

            var response = new AccountTotalBalanceDTO
            (
                accountType,
                totalBalance
            );

            return TypedResults.Ok(response);

        }
        catch (ArgumentException ex)
        {
                return TypedResults.BadRequest(ex.Message);
        }
    }
)
.WithName("GetTotalBalanceByAccountType")
.WithTags("Accounts")
.WithSummary("Retrieve total balance by account type");

app.Run();

public partial class Program { }
