using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Kcetas.IntegrationTests;

// Shared test steps: over HTTP, with the API's real rules.
public sealed class Scenario(HttpClient admin)
{
    public static async Task<JsonElement> Json(HttpResponseMessage response, HttpStatusCode expected)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"Expected {(int)expected}, got {(int)response.StatusCode}: {body}");
        // Some 409s are plain text (e.g. "Disconnection is not allowed: ..."): returns empty when it is not JSON.
        if (body.Length == 0 || body[0] is not ('{' or '[')) return default;
        return JsonDocument.Parse(body).RootElement.Clone();
    }

    public async Task<JsonElement> Post(string path, object body, HttpStatusCode expected = HttpStatusCode.OK) =>
        await Json(await admin.PostAsJsonAsync(path, body, ApiFixture.Json), expected);

    public async Task<JsonElement> Get(string path) => await Json(await admin.GetAsync(path), HttpStatusCode.OK);

    public static string NationalId()
    {
        var r = Random.Shared;
        var d = new int[11];
        d[0] = r.Next(1, 10);
        for (var i = 1; i < 9; i++) d[i] = r.Next(10);
        d[9] = (((d[0] + d[2] + d[4] + d[6] + d[8]) * 7 - (d[1] + d[3] + d[5] + d[7])) % 10 + 10) % 10;
        d[10] = d.Take(10).Sum() % 10;
        return string.Concat(d);
    }

    // Subscriber + connectable point + meter installed by an installation work order (initial index 100) + active contract.
    public async Task<ActiveSubscription> ActiveSubscriptionAsync(Guid technicianId, bool smsConsent = true)
    {
        var subscriber = await Post("/subscribers", new
        {
            type = "Individual", firstName = "Test", lastName = "Abone", nationalId = NationalId(),
            phone = "0532 000 11 22", smsConsent, syntheticDataConfirmed = true
        }, HttpStatusCode.Created);

        var point = await Post("/consumption-points", new
        {
            districtId = 3807, neighborhood = "Test", addressLine = "Test Sk. 1", connectionPowerKw = 7.5, consumerGroup = "Residential"
        }, HttpStatusCode.Created);
        var pointId = point.GetProperty("id").GetGuid();
        await Post($"/consumption-points/{pointId}/approve-connection", new { });

        var meter = await Post("/meters", new { serialNumber = "T-" + Guid.NewGuid().ToString("N")[..12], manufactureYear = 2025, phase = "SinglePhase" }, HttpStatusCode.Created);
        var meterId = meter.GetProperty("id").GetGuid();

        var workOrder = await Post("/work-orders", new { type = "MeterInstallation", consumptionPointId = pointId }, HttpStatusCode.Created);
        var workOrderId = workOrder.GetProperty("id").GetGuid();
        await Post($"/work-orders/{workOrderId}/assign", new { userId = technicianId });

        return new ActiveSubscription(this, subscriber.GetProperty("id").GetGuid(), pointId, meterId, workOrderId);
    }

    public sealed record ActiveSubscription(Scenario S, Guid SubscriberId, Guid PointId, Guid MeterId, Guid InstallationWorkOrderId)
    {
        public Guid SubscriptionId { get; private set; }

        // The technician completes the installation work order; the contract is opened and activated.
        public async Task CompleteAsync(HttpClient technician)
        {
            await Json(await technician.PostAsJsonAsync($"/work-orders/{InstallationWorkOrderId}/start", new { }), HttpStatusCode.OK);
            await Json(await technician.PostAsJsonAsync($"/work-orders/{InstallationWorkOrderId}/complete",
                new { newMeterId = MeterId, sealNumber = "MH-1", initialReading = 100 }), HttpStatusCode.OK);

            var subscription = await S.Post("/subscriptions", new
            {
                subscriberId = SubscriberId, consumptionPointId = PointId,
                startDate = DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd"), securityDeposit = 0
            }, HttpStatusCode.Created);

            SubscriptionId = subscription.GetProperty("id").GetGuid();
            await S.Post($"/subscriptions/{SubscriptionId}/activate", new { });
        }

        // Reading + invoice + approval: the Id of the approved invoice.
        public async Task<Guid> BillAsync(decimal reading)
        {
            await S.Post($"/meters/{MeterId}/readings", new { value = reading }, HttpStatusCode.Created);
            var invoice = await S.Post("/invoices", new { subscriptionId = SubscriptionId }, HttpStatusCode.Created);
            var id = invoice.GetProperty("id").GetGuid();
            await S.Post($"/invoices/{id}/approve", new { });
            return id;
        }
    }
}
