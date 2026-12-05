using Kcetas.Auth.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Kcetas.Auth.Infrastructure;

// Deletes expired or revoked refresh tokens (each sign-in adds a row; the table must not grow forever).
// Revoked ones are kept a while longer for reuse detection.
public sealed class RefreshTokenCleanup(IServiceScopeFactory scopes, TimeProvider clock, ILogger<RefreshTokenCleanup> logger) : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromHours(6);
    public static readonly TimeSpan KeepFor = TimeSpan.FromDays(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // First run a little after startup (so it does not slow startup down), then periodically.
        await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        using var timer = new PeriodicTimer(Interval);

        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
                var threshold = clock.GetUtcNow() - KeepFor;

                // ExecuteDelete: a single DELETE without loading rows into memory.
                var deleted = await db.RefreshTokens
                    .Where(x => x.ExpiresAt < threshold || x.RevokedAt < threshold)
                    .ExecuteDeleteAsync(stoppingToken);

                if (deleted > 0) logger.LogInformation("Deleted {Count} old refresh tokens.", deleted);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                logger.LogError(e, "Refresh token cleanup failed; will retry on the next run.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
