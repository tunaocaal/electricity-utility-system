using Kcetas.Audit.Infrastructure;
using Kcetas.Audit.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Kcetas.Audit;

// Audit log: bütün modüllerin veri değişikliklerini dinler (AuditInterceptor) ve audit şemasına yazar.
// Diğer modüller Audit'e referans vermez; AddDbContext'lerinde DI'daki IInterceptor'ları eklemeleri yeter.
public static class AuditModule
{
    public static IMvcBuilder AddAuditModule(this IMvcBuilder mvc, string connectionString)
    {
        var services = mvc.Services;

        services.AddDbContext<AuditDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", AuditDbContext.Schema)));

        services.AddHttpContextAccessor();
        services.TryAddSingleton(TimeProvider.System);

        // Singleton: tüm DbContext'ler aynı dinleyiciyi paylaşır (içindeki durum DbContext başına ayrı tutuluyor).
        services.AddSingleton<AuditInterceptor>();
        services.AddSingleton<IInterceptor>(sp => sp.GetRequiredService<AuditInterceptor>());

        return mvc;
    }
}
