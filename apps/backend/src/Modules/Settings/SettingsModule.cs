using Kcetas.Settings.Contracts;
using Kcetas.Settings.Infrastructure.Persistence;
using Kcetas.Settings.Integration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Kcetas.Settings;

// Operating parameters (requirement 10.2): due days, disconnection waiting period, fees, thresholds, retry count.
public static class SettingsModule
{
    public static IMvcBuilder AddSettingsModule(this IMvcBuilder mvc, string connectionString)
    {
        mvc.Services.AddDbContext<SettingsDbContext>((sp, options) =>
            options.AddInterceptors(sp.GetServices<IInterceptor>()).UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", SettingsDbContext.Schema)));

        mvc.Services.TryAddSingleton(TimeProvider.System);
        mvc.Services.AddScoped<ISystemParameters, SystemParametersReader>();

        return mvc;
    }
}
