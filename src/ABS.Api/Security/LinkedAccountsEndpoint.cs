using ABS.Application.Interfaces;
using ABS.Application.Models;

namespace ABS.Api.Security;

/// <summary>Only routes marked with this metadata can expand an authorized customer into accounts.</summary>
internal sealed class LinkedAccountsEndpoint
{
    public static async Task<IResult> RespondAsync(
        HttpContext context, CustomerInquiryResult? customer, bool publicAccess)
    {
        if (customer is null)
            return Results.NotFound();
        if (context.GetEndpoint()?.Metadata.GetMetadata<LinkedAccountsEndpoint>() is null)
            return Results.Ok(customer);

        var repository = context.RequestServices.GetService<ILinkedAccountRepository>();
        if (repository is null)
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);

        var accounts = await repository.GetLinkedAccountsAsync(
            customer.CustomerId, customer.CustomerNumber, context.RequestAborted);
        if (!publicAccess)
            return Results.Ok(accounts);

        // Publishing a customer never implicitly publishes a balance.
        var publications = context.RequestServices.GetRequiredService<IConfiguration>()
            .GetSection("Preview:PublishedAccounts");
        return Results.Ok(accounts.Where(link =>
            long.TryParse(publications[link.Account.AccountNumber], out var id) &&
            id > 0 && id == link.Account.AccountId).ToArray());
    }
}
