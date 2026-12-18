using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace ArumBank.API.Extensions;

public static class RateLimitPolicies
{
    public const string Auth = "AuthPolicy";
    public const string Transaction = "TransactionPolicy";
    public const string General = "GeneralPolicy";
}

public static class RateLimitingExtensions
{
    public static IServiceCollection AddArumRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // 5 req/min per client IP: login, signup, OTP endpoints
            options.AddPolicy(RateLimitPolicies.Auth, ctx =>
                RateLimitPartition.GetFixedWindowLimiter(ClientIp(ctx), _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 5,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));

            // 20 req/min per user, sliding window: money movement
            options.AddPolicy(RateLimitPolicies.Transaction, ctx =>
                RateLimitPartition.GetSlidingWindowLimiter(UserOrIp(ctx), _ => new SlidingWindowRateLimiterOptions
                {
                    PermitLimit = 20,
                    Window = TimeSpan.FromMinutes(1),
                    SegmentsPerWindow = 6,
                    QueueLimit = 0
                }));

            // 100 req/min per user, fixed window: everything else
            options.AddPolicy(RateLimitPolicies.General, ctx =>
                RateLimitPartition.GetFixedWindowLimiter(UserOrIp(ctx), _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 100,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));

            options.OnRejected = async (context, ct) =>
            {
                var http = context.HttpContext;
                http.Response.StatusCode = StatusCodes.Status429TooManyRequests;

                var retryAfter = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var ra)
                    ? (int)Math.Ceiling(ra.TotalSeconds)
                    : 60;
                http.Response.Headers.RetryAfter = retryAfter.ToString();

                await http.Response.WriteAsJsonAsync(new
                {
                    type = "https://httpstatuses.io/429",
                    title = "Too many requests",
                    status = 429,
                    detail = $"Rate limit exceeded. Retry after {retryAfter} seconds.",
                    traceId = http.TraceIdentifier
                }, ct);
            };
        });
        return services;
    }

    // Behind a load balancer the real IP arrives via ForwardedHeaders middleware (configured in Program.cs).
    private static string ClientIp(HttpContext ctx) => ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private static string UserOrIp(HttpContext ctx)
    {
        var id = ctx.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? ctx.User.FindFirstValue("sub");
        return id is null ? $"ip:{ClientIp(ctx)}" : $"u:{id}";
    }
}
