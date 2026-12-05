using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kcetas.Subscriptions.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSubscriberSearchIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,");
        
            // Added by hand: trigram (GIN) indexes for the ILIKE '%...%' search. The expression must be EXACTLY
            // the SQL EF Core generates (the COALESCE concatenation), otherwise Postgres does not use the index.
            migrationBuilder.Sql("""
                CREATE INDEX IF NOT EXISTS ix_subscribers_name_trgm ON subscriptions.subscribers
                    USING gin ((COALESCE(first_name, '') || ' ' || COALESCE(last_name, '')) gin_trgm_ops);
                CREATE INDEX IF NOT EXISTS ix_subscribers_company_trgm ON subscriptions.subscribers
                    USING gin (company_name gin_trgm_ops);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS subscriptions.ix_subscribers_name_trgm; DROP INDEX IF EXISTS subscriptions.ix_subscribers_company_trgm;");

            migrationBuilder.AlterDatabase()
                .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,");
        }
    }
}
