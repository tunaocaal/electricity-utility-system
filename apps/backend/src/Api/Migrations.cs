using Microsoft.EntityFrameworkCore;

// `dotnet Api.dll --migrate`: bütün modüllerin migration'larını uygula ve çık (Docker / CI / ilk kurulum).
// Modül eklenince burası değişmez: DI'da kayıtlı her DbContext bulunur.
internal static class Migrations
{
    public const string Flag = "--migrate";

    public static async Task RunAsync(IServiceProvider services, ILogger logger)
    {
        using var scope = services.CreateScope();

        // Modül derlemeleri (Kcetas.*) AddXxxModule çağrılarıyla zaten yüklendi.
        var contextTypes = AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => a.GetName().Name?.StartsWith("Kcetas.", StringComparison.Ordinal) == true)
            .SelectMany(a => a.GetTypes())
            .Where(t => t is { IsClass: true, IsAbstract: false } && t.IsSubclassOf(typeof(DbContext)))
            .OrderBy(t => t.Name)
            .ToList();

        foreach (var type in contextTypes)
        {
            if (scope.ServiceProvider.GetService(type) is not DbContext context) continue;

            var pending = (await context.Database.GetPendingMigrationsAsync()).ToList();
            logger.LogInformation("{Context}: {Count} pending migration(s)", type.Name, pending.Count);

            await context.Database.MigrateAsync();
        }
    }
}
