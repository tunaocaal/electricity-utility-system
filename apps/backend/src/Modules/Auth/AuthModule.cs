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

// Users and sign-in. Other modules depend on it only through Kcetas.Auth.Contracts.
public static class AuthModule
{
    public static IMvcBuilder AddAuthModule(
        this IMvcBuilder mvc,
        IConfiguration configuration,
        string connectionString)
    {
        var services = mvc.Services;

        services.AddDbContext<AuthDbContext>((sp, options) =>
            // EF listeners from DI (the audit log interceptor when the Audit module is registered); the module does not know Audit.
            options.AddInterceptors(sp.GetServices<IInterceptor>()).UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__ef_migrations_history", AuthDbContext.Schema)));

        // Password hashing: ASP.NET Core's built-in PasswordHasher (no extra package).
        services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();

        // "What time is it?" from one place: tests can replace it with a fixed clock.
        services.TryAddSingleton(TimeProvider.System);

        // JWT issuer. The key comes from .env; without it the application does not start.
        var jwtSecret = configuration["JWT_SECRET"]
            ?? throw new InvalidOperationException("JWT_SECRET is missing.");

        services.AddSingleton(sp => new TokenIssuer(jwtSecret, sp.GetRequiredService<TimeProvider>()));

        // Helper that issues the access + refresh token pair (used by login and refresh). Scoped
        // because it uses the DbContext: new per request.
        services.AddScoped<Sessions>();

        // The interface other modules use to ask about users (see Contracts/IUsers).
        services.AddScoped<IUsers, Users>();

        // Validate the "Authorization: Bearer <token>" header of incoming
        // requests. Same key, issuer and audience as the tokens TokenIssuer
        // creates.
        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                // Keep claim names as they are ("sub" -> "sub"); otherwise .NET maps them
                // to long XML names (http://schemas.xmlsoap.org/.../nameidentifier).
                options.MapInboundClaims = false;

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = TokenIssuer.Issuer,
                    ValidAudience = TokenIssuer.Audience,
                    IssuerSigningKey = TokenIssuer.CreateKey(jwtSecret),
                    // Which claim User.IsInRole / [Authorize(Roles=...)] and User.Identity.Name read.
                    RoleClaimType = TokenIssuer.RoleClaim,
                    NameClaimType = AuthClaims.UserId,
                    // The default tolerance is 5 minutes; reject an expired token after 30 seconds.
                    ClockSkew = TimeSpan.FromSeconds(30)
                };
            });

        // Who can do what: one place. Admin is in every policy.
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
            // Objections / complaints: the customer representative records them, the billing specialist
            // reviews invoice objections. The text may contain personal information: meter readers do
            // not see it.
            Policy(AuthPolicies.ManageComplaints, UserRole.CustomerRepresentative, UserRole.BillingSpecialist);
            Policy(AuthPolicies.ViewComplaints, UserRole.CustomerRepresentative, UserRole.BillingSpecialist, UserRole.Auditor);
            Policy(AuthPolicies.ManageIntegrations, UserRole.IntegrationAdmin);
            Policy(AuthPolicies.ViewAuditLog, UserRole.Auditor);
            Policy(AuthPolicies.ManageSubscriberProtection, UserRole.ContractOfficer);
            Policy(AuthPolicies.ViewReports, UserRole.Auditor, UserRole.BillingSpecialist, UserRole.FieldSupervisor, UserRole.IntegrationAdmin);
        });

        // The auditor is read-only: reject every request except GET (sign-in/sign-out endpoints excluded).
        mvc.AddMvcOptions(o => o.Filters.Add<ReadOnlyRoleFilter>());

        // Per-IP request limit on the sign-in endpoints (see AuthRateLimits).
        services.AddAuthRateLimits(int.TryParse(configuration[AuthRateLimits.PermitLimitKey], out var limit) && limit > 0
            ? limit
            : AuthRateLimits.DefaultPermitLimit);

        // First admin: created at startup when ADMIN_EMAIL + ADMIN_PASSWORD are in .env.
        services.AddHostedService<AdminBootstrapper>();

        // Periodic cleanup of old session tokens.
        services.AddHostedService<RefreshTokenCleanup>();

        return mvc;
    }
}
