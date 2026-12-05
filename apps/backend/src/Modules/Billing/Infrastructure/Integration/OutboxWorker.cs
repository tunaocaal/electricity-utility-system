using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Kcetas.Billing.Infrastructure.Integration;

// Background worker (requirement 6.2.1 "worker/cron job"): sends pending messages every few seconds.
public sealed class OutboxWorker(IServiceScopeFactory scopes, ILogger<OutboxWorker> logger) : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                // The worker lives as long as the application; a DbContext is short-lived: a new scope per round.
                using var scope = scopes.CreateScope();
                var dispatcher = scope.ServiceProvider.GetRequiredService<OutboxDispatcher>();

                // When work has piled up keep going until it is empty (at most BatchSize per round).
                while (await dispatcher.DispatchDueAsync(stoppingToken) == OutboxDispatcher.BatchSize) { }
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                // An error in one round must not kill the worker (e.g. the database is briefly down); try again next round.
                logger.LogError(e, "Outbox dispatch failed; will retry on the next tick.");
            }
        }
    }
}
