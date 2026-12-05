using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;

namespace Kcetas.Auth.Infrastructure;

// Giriş uçlarına IP başına istek sınırı. Hesap kilidinden farkı:
//   kilit       -> tek bir HESABA çok deneme (biri ali@'nin şifresini deniyor)
//   rate limit  -> tek bir IP'den çok istek (biri 1000 farklı e-postayı deniyor)
// İkisi birlikte kaba kuvvet saldırısını yavaşlatır.
public static class AuthRateLimits
{
    public const string Policy = "auth";

    public const int PermitLimit = 10;
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    public static IServiceCollection AddAuthRateLimits(this IServiceCollection services)
    {
        return services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // İstemciye ne kadar beklemesi gerektiğini söyle (Retry-After: saniye).
            options.OnRejected = (context, _) =>
            {
                context.HttpContext.Response.Headers.RetryAfter = ((int)Window.TotalSeconds).ToString();
                return ValueTask.CompletedTask;
            };

            // Her IP'nin kendi sayacı: dakikada 10 istek, fazlası beklemeden reddedilir.
            // Not: API ileride bir proxy (nginx vb.) arkasına girerse RemoteIpAddress proxy'nin IP'si
            // olur; o zaman ForwardedHeaders ayarı gerekir, yoksa herkes aynı sayacı paylaşır.
            options.AddPolicy(Policy, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = PermitLimit,
                        Window = Window,
                        QueueLimit = 0
                    }));
        });
    }
}
