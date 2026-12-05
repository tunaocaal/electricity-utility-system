using Npgsql;

namespace Kcetas.DevSeed;

// Demo verisini "[DEMO]" / "DEMO-" işaretlerinden bularak siler (yabancı anahtar sırasıyla, tek transaction).
internal static class DemoCleaner
{
    public static async Task<long> CleanAsync(NpgsqlDataSource data)
    {
        await using var connection = await data.OpenConnectionAsync();
        await using var tx = await connection.BeginTransactionAsync();

        string[] statements =
        [
            // Kalemler ve fatura-okuma bağları faturayla birlikte silinir (cascade).
            """
            DELETE FROM billing.invoices WHERE subscription_id IN (
              SELECT s.id FROM subscriptions.subscriptions s JOIN subscriptions.subscribers b ON b.id = s.subscriber_id
              WHERE b.last_name LIKE '%[DEMO]')
            """,
            "DELETE FROM meters.meter_readings WHERE meter_id IN (SELECT id FROM meters.meters WHERE serial_number LIKE 'DEMO-%')",
            "DELETE FROM meters.meters WHERE serial_number LIKE 'DEMO-%'",
            "DELETE FROM subscriptions.subscriptions WHERE subscriber_id IN (SELECT id FROM subscriptions.subscribers WHERE last_name LIKE '%[DEMO]')",
            "DELETE FROM subscriptions.subscribers WHERE last_name LIKE '%[DEMO]'",
            "DELETE FROM subscriptions.consumption_points WHERE address_line LIKE '%[DEMO]'"
        ];

        long total = 0;

        foreach (var sql in statements)
        {
            await using var command = new NpgsqlCommand(sql, connection, tx) { CommandTimeout = 600 };
            total += await command.ExecuteNonQueryAsync();
        }

        await tx.CommitAsync();
        return total;
    }
}
