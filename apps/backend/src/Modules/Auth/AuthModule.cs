using Kcetas.Auth.Contracts;
using Kcetas.Auth.Domain;
using Kcetas.Auth.Features;
using Kcetas.Auth.Infrastructure;
using Kcetas.Auth.Integration;
using Kcetas.Auth.Infrastructure.Persistence;
using Kcetas.Auth.Infrastructure.Tokens;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;

namespace Kcetas.Auth;

// Kullanıcılar ve giriş. Diğer modüller buna sadece Kcetas.Auth.Contracts üzerinden bağlanır.
public static class AuthModule
{
    public static IMvcBuilder AddAuthModule(
        this IMvcBuilder mvc,
        IConfiguration configuration,
        string connectionString)
    {
        var services = mvc.Services;

        services.AddDbContext<AuthDbContext>((sp, options) =>
            // DI'daki EF dinleyicileri (Audit modülü kayıtlıysa audit log interceptor'ı); modül Audit'i tanımaz.
            options.AddInterceptors(sp.GetServices<IInterceptor>()).UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", AuthDbContext.Schema)));

        // Şifre hash'leme: ASP.NET Core'un hazır PasswordHasher'ı (ek paket gerekmez).
        services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();

        // "Şu an saat kaç?" sorusu tek yerden: testte sabit bir saatle değiştirilebilir.
        services.TryAddSingleton(TimeProvider.System);

        // JWT üretici. Anahtar .env'den; yoksa uygulama hiç açılmaz.
        var jwtSecret = configuration["JWT_SECRET"]
            ?? throw new InvalidOperationException("JWT_SECRET is missing.");

        services.AddSingleton(sp => new TokenIssuer(jwtSecret, sp.GetRequiredService<TimeProvider>()));

        // Access + refresh token çiftini veren yardımcı (login ve refresh kullanır). DbContext'i
        // kullandığı için scoped: her istekte yeni.
        services.AddScoped<Sessions>();

        // Diğer modüllerin kullanıcılar hakkında sorduğu arayüz (bkz. Contracts/IUsers).
        services.AddScoped<IUsers, Users>();

        // Gelen isteklerdeki "Authorization: Bearer <token>" başlığını doğrula.
        // TokenIssuer'ın ürettiği token'larla aynı anahtar, issuer ve audience.
        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                // Claim adlarını olduğu gibi bırak ("sub" -> "sub"); yoksa .NET onları uzun
                // XML adlarına çevirir (http://schemas.xmlsoap.org/.../nameidentifier).
                options.MapInboundClaims = false;

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = TokenIssuer.Issuer,
                    ValidAudience = TokenIssuer.Audience,
                    IssuerSigningKey = TokenIssuer.CreateKey(jwtSecret),
                    // User.IsInRole / [Authorize(Roles=...)] hangi claim'e baksın; User.Identity.Name hangisi.
                    RoleClaimType = TokenIssuer.RoleClaim,
                    NameClaimType = AuthClaims.UserId,
                    // Varsayılan 5 dk tolerans; süresi biten token 30 sn sonra reddedilsin.
                    ClockSkew = TimeSpan.FromSeconds(30)
                };
            });

        // Kim neyi yapabilir: tek yer. Admin her politikada var.
        services.AddAuthorization(options =>
        {
            void Policy(string name, params UserRole[] roles) =>
                options.AddPolicy(name, p => p.RequireRole([nameof(UserRole.Admin), .. roles.Select(r => r.ToString())]));

            Policy(AuthPolicies.ManageUsers);
            Policy(AuthPolicies.ManageMeterInstallations);
            Policy(AuthPolicies.ReviewReadings, UserRole.BillingSpecialist);
            Policy(AuthPolicies.ManageWorkOrders, UserRole.FieldSupervisor);
            Policy(AuthPolicies.ManageInvoices, UserRole.BillingSpecialist);
            Policy(AuthPolicies.RecordPayments, UserRole.BillingSpecialist);
            Policy(AuthPolicies.ManageTariffs, UserRole.BillingSpecialist);
            Policy(AuthPolicies.ManageParameters);
            // İtiraz / şikâyet: müşteri temsilcisi kaydeder, faturalama uzmanı fatura itirazını inceler.
            // Metin kişisel bilgi içerebilir: okuma personeli görmez.
            Policy(AuthPolicies.ManageComplaints, UserRole.CustomerRepresentative, UserRole.BillingSpecialist);
            Policy(AuthPolicies.ViewComplaints, UserRole.CustomerRepresentative, UserRole.BillingSpecialist, UserRole.Auditor);
            Policy(AuthPolicies.ManageIntegrations, UserRole.IntegrationAdmin);
            Policy(AuthPolicies.ViewAuditLog, UserRole.Auditor);
            Policy(AuthPolicies.ManageSubscriberProtection, UserRole.ContractOfficer);
            Policy(AuthPolicies.ViewReports, UserRole.Auditor, UserRole.BillingSpecialist, UserRole.FieldSupervisor, UserRole.IntegrationAdmin);
        });

        // Denetçi salt okunur: GET dışındaki her isteği reddet (giriş/çıkış uçları hariç).
        mvc.AddMvcOptions(o => o.Filters.Add<ReadOnlyRoleFilter>());

        // Giriş uçlarına IP başına istek sınırı (bkz. AuthRateLimits).
        services.AddAuthRateLimits(int.TryParse(configuration[AuthRateLimits.PermitLimitKey], out var limit) && limit > 0
            ? limit
            : AuthRateLimits.DefaultPermitLimit);

        // İlk admin: ADMIN_EMAIL + ADMIN_PASSWORD .env'de varsa uygulama açılırken oluşturulur.
        services.AddHostedService<AdminBootstrapper>();

        // Eski oturum token'larının periyodik temizliği.
        services.AddHostedService<RefreshTokenCleanup>();

        return mvc;
    }
}
