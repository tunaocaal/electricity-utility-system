using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Kcetas.Billing.Infrastructure.Integration;

// Arka plan işçisi (gereksinim 6.2.1 "worker/cron job"): birkaç saniyede bir bekleyen mesajları gönderir.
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
                // İşçi uygulama boyunca yaşar; DbContext kısa ömürlü: her turda yeni scope.
                using var scope = scopes.CreateScope();
                var dispatcher = scope.ServiceProvider.GetRequiredService<OutboxDispatcher>();

                // Birikmiş iş varsa boşalana kadar devam (her tur en fazla BatchSize).
                while (await dispatcher.DispatchDueAsync(stoppingToken) == OutboxDispatcher.BatchSize) { }
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                // Bir turdaki hata işçiyi öldürmesin (örn. veritabanı geçici kapalı); sonraki turda tekrar.
                logger.LogError(e, "Outbox dispatch failed; will retry on the next tick.");
            }
        }
    }
}
