using Kcetas.Documents.Contracts;
using Kcetas.Meters.Contracts;
using Kcetas.Meters.Features.Readings;
using Kcetas.Meters.Infrastructure.Persistence;
using Kcetas.Meters.Integration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Kcetas.Meters;

// Meters. Depends on Auth only through Kcetas.Auth.Contracts (the signed-in user's Id).
public static class MetersModule
{
    public static IMvcBuilder AddMetersModule(this IMvcBuilder mvc, string connectionString)
    {
        mvc.Services.AddDbContext<MetersDbContext>((sp, options) =>
            // EF listeners from DI (the audit log interceptor when the Audit module is registered); the module does not know Audit.
            options.AddInterceptors(sp.GetServices<IInterceptor>()).UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", MetersDbContext.Schema)));

        mvc.Services.TryAddSingleton(TimeProvider.System);

        // The interface other modules use to install/remove meters (see Contracts/IMeterInstallations).
        mvc.Services.AddScoped<IMeterInstallations, MeterInstallations>();
        mvc.Services.AddScoped<IMeterReadings, MeterReadings>();
        mvc.Services.AddScoped<IMeterOperations, MeterOperations>();
        mvc.Services.AddScoped<IDocumentOwner, MeterReadingDocumentOwner>();
        mvc.Services.AddScoped<ReadingRecorder>();

        return mvc;
    }
}
