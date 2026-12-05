using System.Diagnostics;
using DotNetEnv;
using Kcetas.DevSeed;
using Npgsql;

// Usage (from apps/backend):
//   dotnet run --project src/Tools/DevSeed                 -> demo data with 25,000 subscribers (~1.7 million rows)
//   dotnet run --project src/Tools/DevSeed -- --count 5000
//   dotnet run --project src/Tools/DevSeed -- --clean      -> delete the demo data
// || The tables must already exist from the migrations (the database the API uses).

Env.NoClobber().TraversePath().Load();

string Need(string name) => Environment.GetEnvironmentVariable(name) ?? throw new InvalidOperationException($"{name} is missing.");

var connectionString = new NpgsqlConnectionStringBuilder
{
    Host = Environment.GetEnvironmentVariable("POSTGRES_HOST") ?? "localhost",
    Port = 5432,
    Database = Need("POSTGRES_DB"),
    Username = Need("POSTGRES_USER"),
    Password = Need("POSTGRES_PASSWORD"),
    // COPY can take a while.
    CommandTimeout = 600
}.ConnectionString;

await using var data = NpgsqlDataSource.Create(connectionString);

if (args.Contains("--clean"))
{
    var removed = await DemoCleaner.CleanAsync(data);
    Console.WriteLine($"Demo verisi silindi: {removed:N0} satır.");
    return;
}

var countIndex = Array.IndexOf(args, "--count");
var count = countIndex >= 0 ? int.Parse(args[countIndex + 1]) : 25_000;

var watch = Stopwatch.StartNew();
var plan = DemoGenerator.Generate(count, seed: 2026);
Console.WriteLine($"Üretildi ({watch.Elapsed.TotalSeconds:0.0} sn): {plan.Summary}");

watch.Restart();
var written = await DemoWriter.WriteAsync(data, plan);
Console.WriteLine($"Yazıldı ({watch.Elapsed.TotalSeconds:0.0} sn): toplam {written:N0} satır.");
