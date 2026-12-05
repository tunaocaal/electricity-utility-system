using System.Net;
using System.Net.Http.Json;

namespace Kcetas.IntegrationTests;

// Requirement 11.1 demo scenarios, through the real database and HTTP pipeline.
[Collection(ApiCollection.Name)]
public class FlowTests(ApiFixture api)
{
    [Fact]
    public async Task Auth_roles_and_masking()
    {
        var anonymous = api.Anonymous();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/subscribers")).StatusCode);

        var wrong = await anonymous.PostAsJsonAsync("/auth/login", new { email = ApiFixture.AdminEmail, password = "wrong" });
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);

        var (reader, _) = await api.UserAsync("MeterReader");
        Assert.Equal(HttpStatusCode.Forbidden, (await reader.PostAsJsonAsync("/auth/register", new { email = "x@y.com", password = "Test-Pass-123" })).StatusCode);

        // A meter reader sees the national id masked, a customer representative in full.
        var s = new Scenario(await api.AdminAsync());
        var tckn = Scenario.NationalId();
        var subscriber = await s.Post("/subscribers", new { type = "Individual", firstName = "K", lastName = "V", nationalId = tckn, phone = "0532 111 22 33", syntheticDataConfirmed = true }, HttpStatusCode.Created);
        var id = subscriber.GetProperty("id").GetGuid();

        var masked = await Scenario.Json(await reader.GetAsync($"/subscribers/{id}"), HttpStatusCode.OK);
        Assert.Equal($"{tckn[..2]}*******{tckn[^2..]}", masked.GetProperty("nationalId").GetString());

        var (rep, _) = await api.UserAsync("CustomerRepresentative");
        var open = await Scenario.Json(await rep.GetAsync($"/subscribers/{id}"), HttpStatusCode.OK);
        Assert.Equal(tckn, open.GetProperty("nationalId").GetString());
    }

    [Fact]
    public async Task Demo_mode_requires_a_synthetic_data_confirmation()
    {
        var s = new Scenario(await api.AdminAsync());

        var rejected = await s.Post("/subscribers", new { type = "Individual", firstName = "A", lastName = "B", nationalId = Scenario.NationalId(), phone = "0532 111 22 33" }, HttpStatusCode.BadRequest);

        Assert.True(rejected.GetProperty("errors").TryGetProperty("SyntheticDataConfirmed", out _));
    }

    [Fact]
    public async Task New_subscription_routine_invoice_and_outbox()
    {
        var admin = await api.AdminAsync();
        var s = new Scenario(admin);
        var (tech, techId) = await api.UserAsync("MeterReader");

        var sub = await s.ActiveSubscriptionAsync(techId);
        await sub.CompleteAsync(tech);

        var subscription = await s.Get($"/subscriptions/{sub.SubscriptionId}");
        Assert.Equal("Active", subscription.GetProperty("status").GetString());
        Assert.Equal(100m, subscription.GetProperty("startReadingValue").GetDecimal());

        // 150 kWh residential: 499.96 TRY (same as the unit test calculation).
        var invoiceId = await sub.BillAsync(250);
        var invoice = await s.Get($"/invoices/{invoiceId}");
        Assert.Equal(150m, invoice.GetProperty("consumptionKwh").GetDecimal());
        Assert.Equal(499.96m, invoice.GetProperty("total").GetDecimal());
        Assert.Equal("Pending", invoice.GetProperty("integrationStatus").GetString());

        // Approval wrote the GİB + ERP messages to the outbox in the same transaction.
        var outbox = await s.Get($"/integrations/outbox?invoiceId={invoiceId}");
        Assert.Equal(2, outbox.GetProperty("total").GetInt32());

        await s.Post("/integrations/outbox/dispatch", new { });
        invoice = await s.Get($"/invoices/{invoiceId}");
        Assert.Equal("Sent", invoice.GetProperty("integrationStatus").GetString());
    }

    [Fact]
    public async Task Disconnection_and_reconnection_follow_the_debt_rules()
    {
        var admin = await api.AdminAsync();
        var s = new Scenario(admin);
        var (tech, techId) = await api.UserAsync("MeterReader");

        var sub = await s.ActiveSubscriptionAsync(techId);
        await sub.CompleteAsync(tech);
        var invoiceId = await sub.BillAsync(250);

        var disconnection = new { type = "Disconnection", consumptionPointId = sub.PointId };
        await s.Post("/work-orders", disconnection, HttpStatusCode.Conflict);   // no debt

        // Time simulation: past the due date, warning sent, waiting period over.
        await api.SqlAsync($"UPDATE billing.invoices SET due_date = current_date - 20 WHERE id = '{invoiceId}'");
        await s.Post("/collections/overdue-check", new { });
        await api.SqlAsync($"UPDATE billing.invoices SET disconnection_warning_sent_at = now() - interval '10 days' WHERE id = '{invoiceId}'");

        var workOrder = await s.Post("/work-orders", disconnection, HttpStatusCode.Created);
        var workOrderId = workOrder.GetProperty("id").GetGuid();
        await s.Post($"/work-orders/{workOrderId}/assign", new { userId = techId });
        await Scenario.Json(await tech.PostAsJsonAsync($"/work-orders/{workOrderId}/start", new { }), HttpStatusCode.OK);
        await Scenario.Json(await tech.PostAsJsonAsync($"/work-orders/{workOrderId}/complete", new { finalReading = 260, sealNumber = "KS-1" }), HttpStatusCode.OK);

        Assert.Equal("Suspended", (await s.Get($"/subscriptions/{sub.SubscriptionId}")).GetProperty("status").GetString());

        var reconnection = new { type = "Reconnection", consumptionPointId = sub.PointId };
        await s.Post("/work-orders", reconnection, HttpStatusCode.Conflict);    // debt not paid

        var invoice = await s.Get($"/invoices/{invoiceId}");
        await s.Post($"/invoices/{invoiceId}/payments", new { amount = invoice.GetProperty("total").GetDecimal(), channel = "Bank", reference = Guid.NewGuid().ToString() }, HttpStatusCode.Created);

        var reconnect = await s.Post("/work-orders", reconnection, HttpStatusCode.Created);
        var reconnectId = reconnect.GetProperty("id").GetGuid();
        await s.Post($"/work-orders/{reconnectId}/assign", new { userId = techId });
        await Scenario.Json(await tech.PostAsJsonAsync($"/work-orders/{reconnectId}/start", new { }), HttpStatusCode.OK);
        await Scenario.Json(await tech.PostAsJsonAsync($"/work-orders/{reconnectId}/complete", new { sealNumber = "AC-1" }), HttpStatusCode.OK);

        Assert.Equal("Active", (await s.Get($"/subscriptions/{sub.SubscriptionId}")).GetProperty("status").GetString());

        // The reconnection fee is a separate line on the next invoice.
        var next = await sub.BillAsync(300);
        var lines = (await s.Get($"/invoices/{next}")).GetProperty("lines").EnumerateArray().Select(l => l.GetProperty("type").GetString()).ToList();
        Assert.Contains("ServiceCharge", lines);
    }

    [Fact]
    public async Task Termination_opens_a_final_reading_and_a_closing_invoice()
    {
        var s = new Scenario(await api.AdminAsync());
        var (tech, techId) = await api.UserAsync("MeterReader");

        var sub = await s.ActiveSubscriptionAsync(techId);
        await sub.CompleteAsync(tech);

        var terminated = await s.Post($"/subscriptions/{sub.SubscriptionId}/terminate", new { endDate = DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd") });
        var finalId = terminated.GetProperty("finalReadingWorkOrderId").GetGuid();

        await s.Post($"/work-orders/{finalId}/assign", new { userId = techId });
        await Scenario.Json(await tech.PostAsJsonAsync($"/work-orders/{finalId}/start", new { }), HttpStatusCode.OK);
        await Scenario.Json(await tech.PostAsJsonAsync($"/work-orders/{finalId}/complete", new { finalReading = 180 }), HttpStatusCode.OK);

        var closing = await s.Get($"/invoices?subscriptionId={sub.SubscriptionId}&status=Calculated");
        Assert.Equal(1, closing.GetProperty("total").GetInt32());
        Assert.Equal(80m, closing.GetProperty("items")[0].GetProperty("consumptionKwh").GetDecimal());
    }

    [Fact]
    public async Task Offline_sync_is_idempotent()
    {
        var s = new Scenario(await api.AdminAsync());
        var (tech, techId) = await api.UserAsync("MeterReader");
        var sub = await s.ActiveSubscriptionAsync(techId);
        await sub.CompleteAsync(tech);

        var clientId = Guid.NewGuid();
        var batch = new { items = new[] { new { clientId, meterId = sub.MeterId, reading = new { value = 120, readAt = DateTimeOffset.UtcNow } } } };

        var first = await Scenario.Json(await tech.PostAsJsonAsync("/sync/readings", batch), HttpStatusCode.OK);
        var second = await Scenario.Json(await tech.PostAsJsonAsync("/sync/readings", batch), HttpStatusCode.OK);

        Assert.Equal("Created", first[0].GetProperty("status").GetString());
        Assert.Equal("Duplicate", second[0].GetProperty("status").GetString());
        Assert.Equal(first[0].GetProperty("readingId").GetGuid(), second[0].GetProperty("readingId").GetGuid());
    }

    [Fact]
    public async Task Auditor_reads_but_cannot_write()
    {
        var (auditor, _) = await api.UserAsync("Auditor");

        Assert.Equal(HttpStatusCode.OK, (await auditor.GetAsync("/reports/subscriptions")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await auditor.PostAsJsonAsync("/meters", new { serialNumber = "X", manufactureYear = 2025, phase = "SinglePhase" })).StatusCode);
    }
}
