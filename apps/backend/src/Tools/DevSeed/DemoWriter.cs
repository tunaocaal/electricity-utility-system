using Npgsql;
using NpgsqlTypes;

namespace Kcetas.DevSeed;

// Writes the demo data with binary COPY: Postgres's bulk load path instead of row-by-row INSERTs
// (millions of rows in seconds). All in one transaction: if it stops halfway nothing is written.
// || Number / unique code columns (subscriber no, contract no, unique code, invoice no) are NOT in the COPY column
// list: the database default (sequence) fills them for every row.
internal static class DemoWriter
{
    private static readonly Guid System = Guid.Empty;   // "created by": the demo tool

    public static async Task<long> WriteAsync(NpgsqlDataSource data, DemoPlan plan)
    {
        await using var connection = await data.OpenConnectionAsync();
        await using var tx = await connection.BeginTransactionAsync();
        var now = DateTimeOffset.UtcNow;
        long total = 0;

        total += await Copy(connection, "subscriptions.subscribers (id, type, first_name, last_name, national_id, phone, sms_consent, email_consent, created_at, created_by_user_id)",
            plan.Subscribers, (w, s) =>
            {
                w.Write(s.Id); w.Write("Individual"); w.Write(s.FirstName); w.Write(s.LastName); w.Write(s.NationalId); w.Write(s.Phone);
                w.Write(false); w.Write(false); w.Write(now); w.Write(System);
            });

        total += await Copy(connection, "subscriptions.consumption_points (id, status, connection_approved_at, district_id, neighborhood, address_line, connection_power_kw, consumer_group, created_at, created_by_user_id)",
            plan.Points, (w, p) =>
            {
                w.Write(p.Id); w.Write("Active"); w.Write(DemoStart); w.Write(p.DistrictId); w.Write(p.Neighborhood); w.Write(p.AddressLine);
                w.Write(p.PowerKw); w.Write(p.Group.ToString()); w.Write(now); w.Write(System);
            });

        total += await Copy(connection, "meters.meters (id, serial_number, brand, manufacture_year, phase, multiplier, status, consumption_point_id, installed_at, seal_number, created_at, created_by_user_id)",
            plan.Meters, (w, m) =>
            {
                w.Write(m.Id); w.Write(m.Serial); w.Write("DEMO"); w.Write(2025); w.Write("SinglePhase"); w.Write(1m); w.Write("Installed");
                w.Write(m.PointId); w.Write(m.InstalledAt); w.Write("MH-" + m.Serial); w.Write(now); w.Write(System);
            });

        total += await Copy(connection, "subscriptions.subscriptions (id, subscriber_id, consumption_point_id, status, start_date, security_deposit, activated_at, start_meter_id, start_reading_id, start_reading_value, created_at, created_by_user_id)",
            plan.Subscriptions, (w, s) =>
            {
                w.Write(s.Id); w.Write(s.SubscriberId); w.Write(s.PointId); w.Write("Active"); w.Write(DemoGenerator.Start, NpgsqlDbType.Date); w.Write(0m);
                w.Write(DemoStart); w.Write(s.StartReading.MeterId); w.Write(s.StartReading.Id); w.Write(s.StartReading.Value); w.Write(now); w.Write(System);
            });

        total += await Copy(connection, "meters.meter_readings (id, meter_id, consumption_point_id, type, source, status, value, previous_value, consumption, is_anomaly, read_at, read_by_user_id, created_at, billed_invoice_id)",
            plan.Readings, (w, r) =>
            {
                w.Write(r.Id); w.Write(r.MeterId); w.Write(r.PointId); w.Write(r.Type); w.Write("Remote"); w.Write(r.BilledInvoiceId is null ? "Approved" : "Billed");
                w.Write(r.Value); Nullable(w, r.PreviousValue); Nullable(w, r.Consumption); w.Write(false); w.Write(r.ReadAt); w.Write(System); w.Write(r.ReadAt);
                if (r.BilledInvoiceId is { } id) w.Write(id); else w.WriteNull();
            });

        total += await Copy(connection, "billing.invoices (id, status, subscription_id, subscription_number, subscriber_id, subscriber_name, subscriber_is_corporate, consumption_point_id, unique_code, period_start_at, period_end_at, consumption_kwh, tariff_rate_id, subtotal, tax_total, total, issue_date, due_date, created_at, created_by_user_id, approved_at, integration_status, paid_amount, payment_status)",
            plan.Invoices, (w, i) =>
            {
                w.Write(i.Id); w.Write("Approved"); w.Write(i.SubscriptionId); w.Write(0L); w.Write(i.Subscriber.Id); w.Write($"{i.Subscriber.FirstName} {i.Subscriber.LastName}");
                w.Write(false); w.Write(i.Point.Id); w.Write("DEMO"); w.Write(i.PeriodStart); w.Write(i.PeriodEnd); w.Write(i.ConsumptionKwh); w.Write(i.TariffId);
                w.Write(i.Calculated.Subtotal); w.Write(i.Calculated.TaxTotal); w.Write(i.Calculated.Total);
                w.Write(i.IssueDate, NpgsqlDbType.Date); w.Write(i.DueDate, NpgsqlDbType.Date); w.Write(i.PeriodEnd); w.Write(System); w.Write(i.PeriodEnd);
                w.Write("NotQueued"); w.Write(i.Paid ? i.Calculated.Total : 0m); w.Write(i.Paid ? "Paid" : "Unpaid");
            });

        var lines = plan.Invoices.SelectMany(i => i.Calculated.Lines.Select((l, n) => (Invoice: i, Line: l, Order: n + 1))).ToList();
        total += await Copy(connection, "billing.invoice_lines (id, invoice_id, line_order, type, description, quantity, unit_price, amount)",
            lines, (w, x) =>
            {
                w.Write(Guid.CreateVersion7()); w.Write(x.Invoice.Id); w.Write(x.Order); w.Write(x.Line.Type.ToString()); w.Write(x.Line.Description);
                w.Write(x.Line.Quantity); w.Write(x.Line.UnitPrice); w.Write(x.Line.Amount);
            });

        total += await Copy(connection, "billing.invoice_readings (invoice_id, reading_id)",
            plan.Invoices, (w, i) => { w.Write(i.Id); w.Write(i.EndReadingId); });

        // Contract no and unique code on the invoices: filled with the database-assigned values after contracts / points are written with COPY.
        await Exec(connection, """
            UPDATE billing.invoices i
            SET subscription_number = s.number, unique_code = p.unique_code
            FROM subscriptions.subscriptions s JOIN subscriptions.consumption_points p ON p.id = s.consumption_point_id
            WHERE s.id = i.subscription_id AND i.unique_code = 'DEMO'
            """);

        await tx.CommitAsync();

        // Planner statistics: so query plans are chosen correctly after millions of freshly loaded rows.
        await Exec(connection, "ANALYZE");

        return total;
    }

    private static readonly DateTimeOffset DemoStart = new(DemoGenerator.Start.ToDateTime(new TimeOnly(8, 0)), TimeSpan.Zero);

    private static async Task<long> Copy<T>(NpgsqlConnection connection, string target, IReadOnlyCollection<T> rows, Action<NpgsqlBinaryImporter, T> write)
    {
        await using var importer = await connection.BeginBinaryImportAsync($"COPY {target} FROM STDIN (FORMAT BINARY)");

        foreach (var row in rows)
        {
            await importer.StartRowAsync();
            write(importer, row);
        }

        var count = (long)await importer.CompleteAsync();
        Console.WriteLine($"  {target[..target.IndexOf(' ')],-36} {count,12:N0}");
        return count;
    }

    private static void Nullable(NpgsqlBinaryImporter w, decimal? value)
    {
        if (value is { } v) w.Write(v); else w.WriteNull();
    }

    private static async Task<int> Exec(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        return await command.ExecuteNonQueryAsync();
    }
}
