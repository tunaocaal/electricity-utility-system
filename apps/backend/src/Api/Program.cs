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

// .env'yi ortam değişkenlerine yükle, builder'dan ÖNCE olmalı.
// NoClobber: gerçek ortam değişkeni varsa .env onu ezmez.
// TraversePath: .env'yi bulana kadar üst klasörlere çıkar (kökteki kcetas/.env).
Env.NoClobber().TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);

// Beklenmeyen hatalar ProblemDetails olarak (bkz. GlobalExceptionHandler).
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Proxy (nginx, load balancer) arkasında gerçek istemci IP'si: rate limit ve audit log için.
// TRUSTED_PROXIES: güvenilen proxy IP'leri (virgülle). Boşsa X-Forwarded-For dikkate alınmaz (sahtelenebilir).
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
    // Enum'lar JSON'da sayı değil adıyla: "role": "Admin" (0 değil).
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

// CORS: frontend (tarayıcı) başka bir adresten çağırabilsin. İzin verilen adresler CORS_ORIGINS'te
// (virgülle). Geliştirmede varsayılan Next.js (3000) ve Vite (5173). Üretimde boşsa CORS kapalı.
var corsOrigins = (builder.Configuration["CORS_ORIGINS"]
                   ?? (builder.Environment.IsDevelopment() ? "http://localhost:3000,http://localhost:5173" : ""))
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

builder.Services.AddCors(options => options.AddPolicy("Frontend", policy => policy
    .WithOrigins(corsOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()
    // Tarayıcı JavaScript'i bu başlıkları ancak böyle okuyabilir.
    .WithExposedHeaders("X-Data-Mode", "X-Data-Warning", "Retry-After", "Location")));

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

        document.Info = new OpenApiInfo
        {
            Title = "Kcetas Abone Yönetim API",
            Version = "v1",
            Description = "Abone, tüketim noktası, sözleşme, sayaç, endeks, iş emri, fatura, tahsilat ve entegrasyon. " +
                          "Tarifeler simülasyon, dış sistemler mock. Hatalar RFC 9457 ProblemDetails biçiminde döner."
        };

        return Task.CompletedTask;
    });

    // Her uca ortak hata cevaplarını ekle (belgeleyen yoksa): istemci üretecekler hepsini tanısın.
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

        return Task.CompletedTask;
    });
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

app.UseCors("Frontend");

// [EnableRateLimiting] olan uçlarda istek sınırı (aşan istek controller'a hiç ulaşmaz).
app.UseRateLimiter();

// Önce "kim bu?" (token'ı doğrula), sonra "buna izni var mı?" ([Authorize]). Sıra önemli.
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// Entegrasyon testleri (WebApplicationFactory<Program>) için.
public partial class Program;
