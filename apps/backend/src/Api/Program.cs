using DotNetEnv;
using Kcetas.Auth;
using Kcetas.Locations;
using Scalar.AspNetCore;

// .env'yi ortam değişkenlerine yükle, builder'dan ÖNCE olmalı.
// NoClobber: gerçek ortam değişkeni varsa .env onu ezmez.
// TraversePath: .env'yi bulana kadar üst klasörlere çıkar (kökteki kcetas/.env).
Env.NoClobber().TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);

var connectionString = PostgresConnectionString.FromConfiguration(builder.Configuration);

builder.Services
    .AddControllers()
    .AddAuthModule(builder.Configuration, connectionString)
    .AddLocationsModule(connectionString);

builder.Services.AddOpenApi();

var app = builder.Build();

// Sadece geliştirmede: API dokümanı (/openapi/v1.json) ve onu okuyan arayüz (/scalar).
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
