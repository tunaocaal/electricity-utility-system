using Npgsql;

// .env'deki POSTGRES_* değerlerinden Npgsql bağlantı cümlesini kurar.
// docker-compose da aynı değişkenleri kullanır; şifre tek yerde durur.
internal static class PostgresConnectionString
{
    public static string FromConfiguration(IConfiguration configuration)
    {
        // Değişken yoksa uygulama hemen, anlaşılır bir mesajla dursun.
        var database = configuration["POSTGRES_DB"]
            ?? throw new InvalidOperationException("POSTGRES_DB is missing.");

        var username = configuration["POSTGRES_USER"]
            ?? throw new InvalidOperationException("POSTGRES_USER is missing.");

        var password = configuration["POSTGRES_PASSWORD"]
            ?? throw new InvalidOperationException("POSTGRES_PASSWORD is missing.");

        return new NpgsqlConnectionStringBuilder
        {
            // Docker dışında (dotnet run) db'ye compose'un açtığı 127.0.0.1:5432'den ulaşılır: varsayılan localhost.
            // Konteynerde ise compose ağındaki servis adı ("db") POSTGRES_HOST ile verilir.
            Host = configuration["POSTGRES_HOST"] is { Length: > 0 } host ? host : "localhost",
            Port = 5432,
            Database = database,
            Username = username,
            Password = password
        }.ConnectionString;
    }
}
