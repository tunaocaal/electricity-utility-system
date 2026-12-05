using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;

namespace Kcetas.Auth.Infrastructure;

// Per-IP request limit on the sign-in endpoints. The difference from the account lock:
//   lock       -> many attempts on ONE ACCOUNT (someone is trying ali@'s password)
//   rate limit -> many requests from ONE IP (someone is trying 1000 different emails)
// Together they slow down brute-force attacks.
public static class AuthRateLimits
{
    public const string Policy = "auth";

    public const int DefaultPermitLimit = 10;

    // Can be changed with AUTH_RATE_LIMIT_PER_MINUTE (the integration tests sign in many times).
    public const string PermitLimitKey = "AUTH_RATE_LIMIT_PER_MINUTE";
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    public static IServiceCollection AddAuthRateLimits(this IServiceCollection services, int permitLimit)
    {
        return services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // Tell the client how long to wait (Retry-After: seconds).
            options.OnRejected = (context, _) =>
            {
                context.HttpContext.Response.Headers.RetryAfter = ((int)Window.TotalSeconds).ToString();
                return ValueTask.CompletedTask;
            };

            // Each IP has its own counter: permitLimit (default 10) requests per minute; extra requests are
            // rejected without waiting. Note: behind a proxy (nginx etc.) RemoteIpAddress is the proxy's IP;
            // ForwardedHeaders must then be configured (TRUSTED_PROXIES), otherwise everyone shares one counter.
            options.AddPolicy(Policy, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = permitLimit,
                        Window = Window,
                        QueueLimit = 0
                    }));
        });
    }
}
