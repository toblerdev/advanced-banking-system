using ABS.Application.Interfaces;
using ABS.Application.Models;
using ABS.Infrastructure.Security;

namespace ABS.Api.Security;

public static class PublishedCustomerEndpoint
{
    public static void MapPublishedCustomer(this WebApplication app)
    {
        app.MapGet("/api/preview/customers/{number}", GetPublishedCustomer)
            .AllowAnonymous()
            .Produces<CustomerInquiryResult>()
            .Produces(404)
            .Produces(503);
    }

    private static async Task<IResult> GetPublishedCustomer(
        string number, IConfiguration configuration, IServiceProvider services,
        CancellationToken cancellationToken)
    {
        var fixture = PreviewFixtures.Customers.SingleOrDefault(c => c.CustomerNumber == number);
        if (fixture is null ||
            !long.TryParse(configuration[$"Preview:PublishedCustomers:{number}"], out var id) ||
            id <= 0)
        {
            return Results.NotFound();
        }

        // The EF repository also requires live dataset authorization.
        var repository = services.GetService<ICustomerInquiryRepository>();
        if (repository is null)
        {
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        var customer = await repository.GetByIdAsync(id, cancellationToken);
        if (customer is null || customer.CustomerId != id || customer.CustomerNumber != number)
        {
            return Results.NotFound();
        }

        if (!fixture.Matches(customer.IndividualCustomer))
        {
            return Results.NotFound();
        }

        return Results.Ok(CustomerInquiryResult.FromDomain(customer));
    }
}
