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
            // API Docker dışında çalışıyor; db'ye compose'un açtığı 127.0.0.1:5432'den ulaşır.
            // ("db" adı sadece compose ağının içinden, örn. pgAdmin'den çözülür.)
            Host = "localhost",
            Port = 5432,
            Database = database,
            Username = username,
            Password = password
        }.ConnectionString;
    }
}
