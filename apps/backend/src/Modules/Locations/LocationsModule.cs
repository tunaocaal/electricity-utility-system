using Kcetas.Locations.Contracts;
using Kcetas.Locations.Infrastructure.Persistence;
using Kcetas.Locations.Integration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace Kcetas.Locations;

public static class LocationsModule
{
    public static IMvcBuilder AddLocationsModule(this IMvcBuilder mvc, string connectionString)
    {
        mvc.Services.AddDbContext<LocationsDbContext>((sp, options) =>
            // DI'daki EF dinleyicileri (Audit modülü kayıtlıysa audit log interceptor'ı); modül Audit'i tanımaz.
            options.AddInterceptors(sp.GetServices<IInterceptor>()).UseNpgsql(connectionString, npgsql =>
                // Uygulanan migration'ların kaydı da modülün kendi şemasında tutulur.
                npgsql.MigrationsHistoryTable("__ef_migrations_history", LocationsDbContext.Schema)));

        // Diğer modüllerin Locations'a soru sorduğu arayüz (bkz. Contracts/IDistricts).
        mvc.Services.AddScoped<IDistricts, Districts>();

        return mvc;
    }
}
