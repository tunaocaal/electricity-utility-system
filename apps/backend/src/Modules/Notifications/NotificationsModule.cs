using Kcetas.Notifications.Contracts;
using Kcetas.Notifications.Infrastructure.Persistence;
using Kcetas.Notifications.Integration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Kcetas.Notifications;

// SMS / email notifications to subscribers (mock) and the delivery log.
public static class NotificationsModule
{
    public static IMvcBuilder AddNotificationsModule(this IMvcBuilder mvc, string connectionString)
    {
        mvc.Services.AddDbContext<NotificationsDbContext>((sp, options) =>
            // EF listeners from DI (the audit log interceptor when the Audit module is registered); the module does not know Audit.
            options.AddInterceptors(sp.GetServices<IInterceptor>()).UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", NotificationsDbContext.Schema)));

        mvc.Services.TryAddSingleton(TimeProvider.System);
        mvc.Services.AddScoped<INotifier, Notifier>();

        return mvc;
    }
}
