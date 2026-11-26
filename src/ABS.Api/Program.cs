using ABS.Api.Models;
using ABS.Api.Services;
using Microsoft.AspNetCore.Http.HttpResults;
using ABS.Api.DTOS;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddSingleton<AccountsService>();
builder.Services.AddHealthChecks();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapHealthChecks("/health");

app.MapGet("/api/accounts", (AccountsService accountsService) =>
    { 
        var accounts = accountsService.GetAllAccounts();
        return TypedResults.Ok(accounts);
    }
)
.WithName("GetAllAccounts")
.WithTags("Accounts")
.WithSummary("Retrieve all bank accounts");;


app.MapGet("/api/accounts/{id:int}",
    Results<Ok<BankAccount>, NotFound<string>>
    (int id, AccountsService accountsService) =>
    {
        var account = accountsService.GetAccountById(id);

        if (account is null)
        {
            return TypedResults.NotFound(
                $"Account with ID {id} not found."
                );
        }

    return TypedResults.Ok(account);
    }
)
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
