using Kcetas.Complaints;
using Kcetas.Documents;
using Kcetas.Settings;
using System.Text.Json.Serialization;
using DotNetEnv;
using Kcetas.Audit;
using Kcetas.Auth;
using Kcetas.Billing;
using Kcetas.Locations;
using Kcetas.Meters;
using Kcetas.Notifications;
using Kcetas.Subscriptions;
using Kcetas.WorkOrders;
using Microsoft.OpenApi;
using Scalar.AspNetCore;

// Load .env into environment variables; must happen BEFORE the builder.
// NoClobber: a real environment variable wins over .env. TraversePath: walk up
// the folders until .env is found (kcetas/.env at the root).
Env.NoClobber().TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);

// Unexpected errors as ProblemDetails (see GlobalExceptionHandler).
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// The real client IP behind a proxy (nginx, load balancer): for rate limiting and the audit log.
// TRUSTED_PROXIES: trusted proxy IPs (comma-separated). Empty: X-Forwarded-For is ignored (it can be forged).
var trustedProxies = (builder.Configuration["TRUSTED_PROXIES"] ?? "")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
    .Select(System.Net.IPAddress.Parse)
    .ToList();

builder.Services.Configure<Microsoft.AspNetCore.Builder.ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
    foreach (var proxy in trustedProxies) options.KnownProxies.Add(proxy);
});

var connectionString = PostgresConnectionString.FromConfiguration(builder.Configuration);

builder.Services
    .AddControllers()
    // Enums by name in JSON, not by number: "role": "Admin" (not 0).
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    .AddAuthModule(builder.Configuration, connectionString)
    .AddLocationsModule(connectionString)
    .AddMetersModule(connectionString)
    .AddSubscriptionsModule(builder.Configuration, connectionString)
    .AddWorkOrdersModule(connectionString)
    .AddBillingModule(connectionString)
    .AddNotificationsModule(connectionString)
    .AddSettingsModule(connectionString)
    .AddDocumentsModule(connectionString)
    .AddComplaintsModule(connectionString)
    .AddAuditModule(connectionString);

// CORS: let the frontend (browser) call from another origin. Allowed origins come from
// CORS_ORIGINS (comma-separated). Development defaults to Next.js (3000) and Vite (5173). In
// production CORS is off when it is empty.
var corsOrigins = (builder.Configuration["CORS_ORIGINS"]
                   ?? (builder.Environment.IsDevelopment() ? "http://localhost:3000,http://localhost:5173" : ""))
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

builder.Services.AddCors(options => options.AddPolicy("Frontend", policy => policy
    .WithOrigins(corsOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()
    // Browser JavaScript can only read these headers when they are exposed.
    .WithExposedHeaders("X-Data-Mode", "X-Data-Warning", "Retry-After", "Location")));

builder.Services.AddOpenApi(options =>
{
    // Add the "Bearer token" scheme to the document: Scalar shows a field to paste the
    // token and sends the Authorization header when trying protected endpoints.
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "The accessToken from the POST /auth/login response."
        };

        document.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", document)] = [] }];

        // One tag per module, matching the operation tags set below (the generator adds one per controller).
        document.Tags = new HashSet<OpenApiTag>(
            (document.Paths ?? new OpenApiPaths()).Values
                .SelectMany(path => path.Operations?.Values.AsEnumerable() ?? [])
                .SelectMany(operation => operation.Tags ?? new HashSet<OpenApiTagReference>())
                .Select(tag => tag.Name)
                .Where(name => name is not null)
                .Distinct()
                .Order()
                .Select(name => new OpenApiTag { Name = name }));

        document.Info = new OpenApiInfo
        {
            Title = "Kcetas Subscriber Management API",
            Version = "v1",
            Description = "Subscribers, consumption points, contracts, meters, readings, work orders, invoices, payments and integrations. " +
                          "Tariffs are simulation values and external systems are mocks. Errors are returned as RFC 9457 ProblemDetails."
        };

        return Task.CompletedTask;
    });

    // Add the common error responses to every endpoint (unless already documented), so generated clients know all of them.
    options.AddOperationTransformer((operation, context, _) =>
    {
        operation.Responses ??= new OpenApiResponses();

        void Add(string code, string description)
        {
            if (!operation.Responses.ContainsKey(code)) operation.Responses[code] = new OpenApiResponse { Description = description };
        }

        Add("400", "Validation error (ProblemDetails with field errors).");
        Add("401", "Missing or invalid access token.");
        Add("403", "Not allowed for your role.");
        Add("429", "Too many requests (auth endpoints).");

        // Group operations by module (Kcetas.<Module>.Features...) instead of one group per controller.
        if (context.Description.ActionDescriptor is Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor action
            && action.ControllerTypeInfo.Namespace?.Split('.') is [_, var module, ..])
        {
            operation.Tags = new HashSet<OpenApiTagReference> { new(module, context.Document) };
        }

        return Task.CompletedTask;
    });
});

// GET /health: liveness + database reachability, for Docker / load balancer health checks.
builder.Services.AddHealthChecks()
    .AddCheck("database", () =>
    {
        try
        {
            using var connection = new Npgsql.NpgsqlConnection(connectionString);
            connection.Open();
            return Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy();
        }
        catch (Exception e)
        {
            return Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Unhealthy("Database unreachable.", e);
        }
    });

var app = builder.Build();

if (args.Contains(Migrations.Flag))
{
    await Migrations.RunAsync(app.Services, app.Logger);
    return;
}

if (trustedProxies.Count > 0)
{
    app.UseForwardedHeaders();
}

app.UseExceptionHandler();

// GUV-REQ-03: an explicit warning on every response in the demo environment (clients / screens can show it).
if (!string.Equals(builder.Configuration["KCETAS_DATA_MODE"], "Production", StringComparison.OrdinalIgnoreCase))
{
    app.Use((context, next) =>
    {
        context.Response.Headers["X-Data-Mode"] = "Demo";
        context.Response.Headers["X-Data-Warning"] = "Demo environment: do not enter real personal data.";
        return next(context);
    });
}

// Development only: the API document (/openapi/v1.json) and the UI that reads it (/scalar).
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

app.UseCors("Frontend");

// Rate limiting on endpoints with [EnableRateLimiting] (a rejected request never reaches the controller).
app.UseRateLimiter();

// First "who is this?" (validate the token), then "is this allowed?" ([Authorize]). The order matters.
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health").DisableRateLimiting();

app.Run();

// For the integration tests (WebApplicationFactory<Program>).
public partial class Program;
