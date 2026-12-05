using Kcetas.Auth.Domain;
using Kcetas.Auth.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Kcetas.Auth.Infrastructure;

// Chicken-and-egg problem: only an admin can create users, so who creates the first admin?
// Answer: this class, at startup. If there is NO Admin in the database it creates one from
// ADMIN_EMAIL + ADMIN_PASSWORD in .env. If at least one Admin exists it does nothing: even if
// the email in .env changes no second admin is created, and the existing admin's password does
// not change.
public sealed class AdminBootstrapper(
    IServiceScopeFactory scopes,
    IConfiguration configuration,
    IPasswordHasher<User> passwordHasher,
    TimeProvider clock,
    ILogger<AdminBootstrapper> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken ct)
    {
        // A hosted service lives as long as the application (singleton); a DbContext is
        // short-lived (scoped). So the DbContext comes from a scope we open ourselves.
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();

        if (await db.Users.AnyAsync(x => x.Role == UserRole.Admin, ct))
        {
            return;
        }

        var email = configuration["ADMIN_EMAIL"];
        var password = configuration["ADMIN_PASSWORD"];

        // No admin and nothing to create one from: let the application run but say so loudly,
        // because in this state nobody can create users.
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("There is no admin user and ADMIN_EMAIL/ADMIN_PASSWORD are not set: nobody can create users.");
            return;
        }

        if (password.Length < PasswordRules.MinLength)
        {
            throw new InvalidOperationException($"ADMIN_PASSWORD must be at least {PasswordRules.MinLength} characters.");
        }

        var normalized = email.Trim().ToLowerInvariant();

        // If this email is already registered as Staff we do not silently make it Admin
        // (privilege escalation must be a deliberate decision); ADMIN_EMAIL has to be changed
        // to another address.
        if (await db.Users.AnyAsync(x => x.Email == normalized, ct))
        {
            logger.LogWarning("There is no admin user, but {Email} already exists as a non-admin. Set ADMIN_EMAIL to another address.", normalized);
            return;
        }

        var admin = User.Create(normalized, passwordHasher.HashPassword(null!, password), UserRole.Admin, clock.GetUtcNow());

        db.Users.Add(admin);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("No admin user found; created {Email}.", normalized);
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
}
