using Npgsql;

// Builds the Npgsql connection string from the POSTGRES_* values in .env.
// docker-compose uses the same variables, so the password lives in one place.
internal static class PostgresConnectionString
{
    public static string FromConfiguration(IConfiguration configuration)
    {
        // If a variable is missing, stop right away with a clear message.
        var database = configuration["POSTGRES_DB"]
            ?? throw new InvalidOperationException("POSTGRES_DB is missing.");

        var username = configuration["POSTGRES_USER"]
            ?? throw new InvalidOperationException("POSTGRES_USER is missing.");

        var password = configuration["POSTGRES_PASSWORD"]
            ?? throw new InvalidOperationException("POSTGRES_PASSWORD is missing.");

        return new NpgsqlConnectionStringBuilder
        {
            // Outside Docker (dotnet run) the db is reached on 127.0.0.1:5432 published by compose: default
            // localhost. In a container the service name on the compose network ("db") is passed in POSTGRES_HOST.
            Host = configuration["POSTGRES_HOST"] is { Length: > 0 } host ? host : "localhost",
            Port = 5432,
            Database = database,
            Username = username,
            Password = password
        }.ConnectionString;
    }
}
