using Kcetas.Notifications.Contracts;
using Kcetas.Notifications.Infrastructure.Persistence;
using Kcetas.Notifications.Integration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Kcetas.Notifications;

// Aboneye SMS / e-posta bildirimleri (mock) ve gönderim logu.
public static class NotificationsModule
{
    public static IMvcBuilder AddNotificationsModule(this IMvcBuilder mvc, string connectionString)
    {
        mvc.Services.AddDbContext<NotificationsDbContext>((sp, options) =>
            // DI'daki EF dinleyicileri (Audit modülü kayıtlıysa audit log interceptor'ı); modül Audit'i tanımaz.
            options.AddInterceptors(sp.GetServices<IInterceptor>()).UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", NotificationsDbContext.Schema)));

        mvc.Services.TryAddSingleton(TimeProvider.System);
        mvc.Services.AddScoped<INotifier, Notifier>();

        return mvc;
    }
}
