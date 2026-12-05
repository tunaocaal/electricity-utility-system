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

// .env'yi ortam değişkenlerine yükle, builder'dan ÖNCE olmalı.
// NoClobber: gerçek ortam değişkeni varsa .env onu ezmez.
// TraversePath: .env'yi bulana kadar üst klasörlere çıkar (kökteki kcetas/.env).
Env.NoClobber().TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);

var connectionString = PostgresConnectionString.FromConfiguration(builder.Configuration);

builder.Services
    .AddControllers()
    // Enum'lar JSON'da sayı değil adıyla: "role": "Admin" (0 değil).
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    .AddAuthModule(builder.Configuration, connectionString)
    .AddLocationsModule(connectionString)
    .AddMetersModule(connectionString)
    .AddSubscriptionsModule(builder.Configuration, connectionString)
    .AddWorkOrdersModule(connectionString)
    .AddBillingModule(connectionString)
    .AddNotificationsModule(connectionString)
    .AddAuditModule(connectionString);

builder.Services.AddOpenApi(options =>
{
    // Dokümana "Bearer token" giriş yöntemini ekle: Scalar'da token yapıştırma alanı çıkar
    // ve korumalı endpoint'leri denerken Authorization başlığı gönderilir.
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "POST /auth/login cevabındaki accessToken."
        };

        document.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", document)] = [] }];

        return Task.CompletedTask;
    });
});

var app = builder.Build();

// GUV-REQ-03: demo ortamında her cevapta açık uyarı (istemciler / ekranlar bunu gösterebilir).
if (!string.Equals(builder.Configuration["KCETAS_DATA_MODE"], "Production", StringComparison.OrdinalIgnoreCase))
{
    app.Use((context, next) =>
    {
        context.Response.Headers["X-Data-Mode"] = "Demo";
        context.Response.Headers["X-Data-Warning"] = "Demo environment: do not enter real personal data.";
        return next(context);
    });
}

// Sadece geliştirmede: API dokümanı (/openapi/v1.json) ve onu okuyan arayüz (/scalar).
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

// [EnableRateLimiting] olan uçlarda istek sınırı (aşan istek controller'a hiç ulaşmaz).
app.UseRateLimiter();

// Önce "kim bu?" (token'ı doğrula), sonra "buna izni var mı?" ([Authorize]). Sıra önemli.
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
