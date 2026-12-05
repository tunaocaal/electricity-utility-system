using DotNetEnv;
using Kcetas.Locations;

// .env'yi ortam değişkenlerine yükle, builder'dan ÖNCE olmalı.
// NoClobber: gerçek ortam değişkeni varsa .env onu ezmez.
// TraversePath: .env'yi bulana kadar üst klasörlere çıkar (kökteki kcetas/.env).
Env.NoClobber().TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);

var connectionString = PostgresConnectionString.FromConfiguration(builder.Configuration);

builder.Services
    .AddControllers()
    .AddLocationsModule(connectionString);

builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
