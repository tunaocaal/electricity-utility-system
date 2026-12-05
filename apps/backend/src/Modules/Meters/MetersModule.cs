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

// Sayaçlar. Auth'a sadece Kcetas.Auth.Contracts üzerinden bağlı (giriş yapan kullanıcının Id'si).
public static class MetersModule
{
    public static IMvcBuilder AddMetersModule(this IMvcBuilder mvc, string connectionString)
    {
        mvc.Services.AddDbContext<MetersDbContext>((sp, options) =>
            // DI'daki EF dinleyicileri (Audit modülü kayıtlıysa audit log interceptor'ı); modül Audit'i tanımaz.
            options.AddInterceptors(sp.GetServices<IInterceptor>()).UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", MetersDbContext.Schema)));

        mvc.Services.TryAddSingleton(TimeProvider.System);

        // Diğer modüllerin sayaç takma/sökme için kullandığı arayüz (bkz. Contracts/IMeterInstallations).
        mvc.Services.AddScoped<IMeterInstallations, MeterInstallations>();
        mvc.Services.AddScoped<IMeterReadings, MeterReadings>();
        mvc.Services.AddScoped<IMeterOperations, MeterOperations>();
        mvc.Services.AddScoped<IDocumentOwner, MeterReadingDocumentOwner>();
        mvc.Services.AddScoped<ReadingRecorder>();

        return mvc;
    }
}
