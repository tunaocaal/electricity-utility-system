using Kcetas.Audit.Infrastructure;
using Kcetas.Audit.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Kcetas.Audit;

// Audit log: listens to the data changes of every module (AuditInterceptor) and writes them to the audit
// schema. Other modules do not reference Audit; adding the IInterceptors from DI in their AddDbContext is
// enough.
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

        // Singleton: every DbContext shares the same listener (its state is kept per DbContext).
        services.AddSingleton<AuditInterceptor>();
        services.AddSingleton<IInterceptor>(sp => sp.GetRequiredService<AuditInterceptor>());

        return mvc;
    }
}
