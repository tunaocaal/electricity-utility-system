using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DotNetEnv;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Kcetas.IntegrationTests;

// A THROWAWAY database per test run: created on the same Postgres server as the development database as
// "kcetas_test_<time>_<random>", built with the migrations and dropped when the tests finish. The development
// database is not touched. The API runs in memory with WebApplicationFactory, through the real HTTP pipeline.
public sealed class ApiFixture : IAsyncLifetime
{
    public const string AdminEmail = "admin@test.kcetas.com";
    public const string AdminPassword = "Admin-Test-Pass-1!";

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private WebApplicationFactory<Program>? _factory;
    private string _serverConnection = "";

    public string DatabaseName { get; } =
        "kcetas_test_" + DateTime.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture) + "_" + Guid.NewGuid().ToString("N")[..6];

    public string ConnectionString { get; private set; } = "";

    public async Task InitializeAsync()
    {
        Env.NoClobber().TraversePath().Load();

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = Environment.GetEnvironmentVariable("POSTGRES_HOST") ?? "localhost",
            Port = 5432,
            Username = Environment.GetEnvironmentVariable("POSTGRES_USER"),
            Password = Environment.GetEnvironmentVariable("POSTGRES_PASSWORD"),
            Database = "postgres"
        };
        _serverConnection = builder.ConnectionString;
        builder.Database = DatabaseName;
        ConnectionString = builder.ConnectionString;

        await using (var server = new NpgsqlConnection(_serverConnection))
        {
            await server.OpenAsync();
            await using var create = new NpgsqlCommand($"CREATE DATABASE \"{DatabaseName}\"", server);
            await create.ExecuteNonQueryAsync();
        }

        // Real environment variables win over .env (Program loads it with NoClobber): so the API connects to the test database.
        Environment.SetEnvironmentVariable("POSTGRES_DB", DatabaseName);
        Environment.SetEnvironmentVariable("ADMIN_EMAIL", AdminEmail);
        Environment.SetEnvironmentVariable("ADMIN_PASSWORD", AdminPassword);
        Environment.SetEnvironmentVariable("AUTH_RATE_LIMIT_PER_MINUTE", "100000");
        Environment.SetEnvironmentVariable("KCETAS_DATA_MODE", "Demo");

        await MigrateAsync();

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.UseEnvironment("Development"));
        _ = _factory.Server;   // start the host (the first admin is created)
    }

    // The admin is created at startup and the host cannot start without the tables. So the
    // migrations run BEFORE the host: each module's DbContext is built with the history table in
    // its own schema (the same setting as the API).
    private async Task MigrateAsync()
    {
        // Every module assembly in the test folder (including ones not loaded yet).
        var contextTypes = Directory.GetFiles(AppContext.BaseDirectory, "Kcetas.*.dll")
            .Select(path => System.Reflection.Assembly.LoadFrom(path))
            .Where(a => !a.GetName().Name!.EndsWith("Tests", StringComparison.Ordinal))
            .SelectMany(a => a.GetTypes())
            .Where(t => t is { IsClass: true, IsAbstract: false } && t.IsSubclassOf(typeof(DbContext)))
            .Distinct()
            .ToList();

        Assert.True(contextTypes.Count >= 8, $"Expected all module DbContexts, found {contextTypes.Count}.");

        foreach (var type in contextTypes)
        {
            var schema = (string)type.GetField("Schema")!.GetValue(null)!;
            var optionsBuilder = (DbContextOptionsBuilder)Activator.CreateInstance(typeof(DbContextOptionsBuilder<>).MakeGenericType(type))!;
            optionsBuilder.UseNpgsql(ConnectionString, o => o.MigrationsHistoryTable("__ef_migrations_history", schema));

            await using var context = (DbContext)Activator.CreateInstance(type, optionsBuilder.Options)!;
            await context.Database.MigrateAsync();
        }
    }

    public HttpClient Anonymous() => _factory!.CreateClient();

    public async Task<HttpClient> LoginAsync(string email, string password)
    {
        var client = Anonymous();
        var response = await client.PostAsJsonAsync("/auth/login", new { email, password });
        response.EnsureSuccessStatusCode();
        var token = await response.Content.ReadFromJsonAsync<JsonElement>(Json);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.GetProperty("accessToken").GetString());
        return client;
    }

    public Task<HttpClient> AdminAsync() => LoginAsync(AdminEmail, AdminPassword);

    // Creates a new user with a role and signs in with it.
    public async Task<(HttpClient Client, Guid UserId)> UserAsync(string role)
    {
        var admin = await AdminAsync();
        var email = $"{role.ToLowerInvariant()}.{Guid.NewGuid():N}@test.kcetas.com";
        var created = await admin.PostAsJsonAsync("/auth/register", new { email, password = "Test-Pass-123", role });
        created.EnsureSuccessStatusCode();
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>(Json)).GetProperty("id").GetGuid();
        return (await LoginAsync(email, "Test-Pass-123"), id);
    }

    // Direct SQL for test setup such as time simulation.
    public async Task SqlAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    public async Task DisposeAsync()
    {
        if (_factory is not null) await _factory.DisposeAsync();

        NpgsqlConnection.ClearAllPools();

        await using var server = new NpgsqlConnection(_serverConnection);
        await server.OpenAsync();
        await using var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{DatabaseName}\" WITH (FORCE)", server);
        await drop.ExecuteNonQueryAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "api";
}
