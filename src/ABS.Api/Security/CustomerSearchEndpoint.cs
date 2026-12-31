using ABS.Application.Interfaces;
using ABS.Application.Models;
using ABS.Application.Services;
using ABS.Infrastructure.Security;
using System.Globalization;

namespace ABS.Api.Security;

public static class CustomerSearchEndpoint
{
    internal sealed class SearchRoute { }
    private const int Limit = 10;

    public static void MapCustomerSearch(this WebApplication app)
    {
        app.MapGet("/api/customers", SearchOperator)
            .RequireAuthorization(PreviewAuthorization.InquiryPolicy)
            .Produces<CustomerInquiryResult[]>()
            .Produces(400).Produces(401).Produces(403).Produces(503);

        app.MapGet("/api/preview/customers", SearchPublished)
            .WithMetadata(new SearchRoute())
            .AllowAnonymous()
            .Produces<CustomerInquiryResult[]>()
            .Produces(400).Produces(503);
    }

    private static async Task<IResult> SearchOperator(HttpContext context, ICustomerAccessScope scope,
        IServiceProvider services, CancellationToken cancellationToken)
    {
        var identity = await PreviewAuthorization.OperatorIdentityAsync(context);
        if (identity is null)
            return Results.Forbid();

        var query = Parse(context.Request);
        if (query is null)
            return Results.BadRequest();

        var inquiry = services.GetService<CustomerInquiryService>();
        if (inquiry is null)
            return Results.StatusCode(503);

        var results = new List<CustomerInquiryResult>();
        IEnumerable<long> candidates = query.Id is long id
            ? [id] : scope.GetSearchCandidates(identity).Take(Limit);
        foreach (var candidate in candidates)
        {
            var result = await inquiry.GetByIdAsync(identity, candidate, cancellationToken);
            if (result is not null && query.Matches(result.CustomerId, result.CustomerNumber, result.DisplayName))
                results.Add(result);
        }
        return Results.Ok(results);
    }

    private static async Task<IResult> SearchPublished(HttpRequest request,
        IConfiguration configuration, IServiceProvider services, CancellationToken cancellationToken)
    {
        var query = Parse(request);
        if (query is null)
            return Results.BadRequest();

        var results = new List<CustomerInquiryResult>();
        foreach (var fixture in PreviewFixtures.Customers.Take(Limit))
        {
            var number = fixture.CustomerNumber;
            if (!PublishedCustomerEndpoint.TryGetPublishedId(configuration, number, out var id) ||
                !query.Matches(id, number, $"{fixture.FirstName} {fixture.LastName}"))
                continue;

            var repository = services.GetService<ICustomerInquiryRepository>();
            if (repository is null)
                return Results.StatusCode(503);

            var result = await PublishedCustomerEndpoint.ReadFixtureAsync(
                repository, fixture, id, cancellationToken);
            if (result is not null)
                results.Add(result);
        }
        return Results.Ok(results);
    }

    private sealed record Query(string Term, long? Id = null)
    {
        public bool Matches(long id, string number, string displayName) =>
            Id.HasValue ? Id == id :
            number.Equals(Term, StringComparison.OrdinalIgnoreCase) ||
            displayName.Contains(Term, StringComparison.OrdinalIgnoreCase);
    }

    private static Query? Parse(HttpRequest request)
    {
        var query = request.Query;
        if (query.Count != 1 || !query.TryGetValue("q", out var values) ||
            values.Count != 1 || values[0] is not { Length: <= 64 } raw ||
            raw.Any(char.IsControl))
            return null;

        var term = raw.Trim();
        if (term.All(char.IsAsciiDigit))
            return long.TryParse(term, NumberStyles.None, CultureInfo.InvariantCulture, out var id) &&
                id > 0 ? new Query(term, id) : null;

        if (term.Length == 8 && term.StartsWith("DEMO", StringComparison.OrdinalIgnoreCase) &&
            term[4..].All(char.IsAsciiDigit))
            return new Query(term);

        return term.Count(char.IsAsciiLetter) >= 2 &&
            term.All(c => char.IsAsciiLetter(c) || c == ' ') ? new Query(term) : null;
    }
}
