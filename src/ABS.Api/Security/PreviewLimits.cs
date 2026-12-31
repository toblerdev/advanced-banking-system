using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http.Features;

namespace ABS.Api.Security;

public static class PreviewLimits
{
    public static void AddPreviewLimits(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.GlobalLimiter = PartitionedRateLimiter.CreateChained(
                Window(_ => "instance", 300),
                Window(ctx => ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown", 30));
        });
    }

    private static PartitionedRateLimiter<HttpContext> Window(
        Func<HttpContext, string> key, int permits) =>
        PartitionedRateLimiter.Create<HttpContext, string>(context =>
            RateLimitPartition.GetFixedWindowLimiter(key(context), _ => new()
            {
                PermitLimit = permits,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    public static void UsePreviewLimits(this WebApplication app)
    {
        app.UseWhen(ctx => ctx.Request.Path.StartsWithSegments("/api"), api =>
        {
            api.UseRateLimiter();
            api.Use(async (context, next) =>
            {
                context.Response.Headers.CacheControl = "no-store";
                // Inquiry-only release gate, independent of creation configuration.
                if (!HttpMethods.IsGet(context.Request.Method))
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return;
                }

                if (context.Features.Get<IHttpRequestBodyDetectionFeature>()?.CanHaveBody == true ||
                    context.Request.ContentLength > 0 || context.Request.Headers.ContainsKey("Transfer-Encoding"))
                {
                    context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
                    return;
                }

                if (context.Request.Path.StartsWithSegments("/api/preview") &&
                    context.Request.QueryString.HasValue &&
                    context.GetEndpoint()?.Metadata.GetMetadata<CustomerSearchEndpoint.SearchRoute>() is null)
                {
                    context.Response.StatusCode = StatusCodes.Status400BadRequest;
                    return;
                }

                await next(context);
            });
        });
    }
}
