using System.Net;
using System.Net.Http.Json;

namespace Kcetas.IntegrationTests;

[Collection(ApiCollection.Name)]
public class ComplaintTests(ApiFixture api)
{
    [Fact]
    public async Task Invoice_objection_lifecycle_and_notification()
    {
        var admin = await api.AdminAsync();
        var s = new Scenario(admin);
        var (tech, techId) = await api.UserAsync("MeterReader");
        var sub = await s.ActiveSubscriptionAsync(techId);
        await sub.CompleteAsync(tech);
        var invoiceId = await sub.BillAsync(250);

        var (rep, _) = await api.UserAsync("CustomerRepresentative");

        // Meter readers do not see complaints.
        Assert.Equal(HttpStatusCode.Forbidden, (await tech.GetAsync("/complaints")).StatusCode);

        // Another subscriber's invoice / an objection without a subject is rejected.
        var other = await s.Post("/subscribers", new { type = "Individual", firstName = "B", lastName = "C", nationalId = Scenario.NationalId(), phone = "0532 111 22 33", syntheticDataConfirmed = true }, HttpStatusCode.Created);
        Assert.Equal(HttpStatusCode.BadRequest, (await rep.PostAsJsonAsync("/complaints", new { type = "InvoiceObjection", channel = "Phone", subscriberId = other.GetProperty("id").GetGuid(), invoiceId, description = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await rep.PostAsJsonAsync("/complaints", new { type = "InvoiceObjection", channel = "Phone", subscriberId = sub.SubscriberId, description = "x" })).StatusCode);

        var request = new { type = "InvoiceObjection", channel = "Phone", subscriberId = sub.SubscriberId, invoiceId, description = "Bu ay fatura çok yüksek geldi." };
        var complaint = await Scenario.Json(await rep.PostAsJsonAsync("/complaints", request), HttpStatusCode.Created);
        var id = complaint.GetProperty("id").GetGuid();

        Assert.Equal("Open", complaint.GetProperty("status").GetString());
        Assert.Equal(sub.SubscriptionId, complaint.GetProperty("subscriptionId").GetGuid());   // faturadan
        Assert.Equal(HttpStatusCode.Conflict, (await rep.PostAsJsonAsync("/complaints", request)).StatusCode);   // a second open objection to the same invoice

        var (billing, _) = await api.UserAsync("BillingSpecialist");
        Assert.Equal("InReview", (await Scenario.Json(await billing.PostAsJsonAsync($"/complaints/{id}/review", new { }), HttpStatusCode.OK)).GetProperty("status").GetString());

        var closed = await Scenario.Json(await billing.PostAsJsonAsync($"/complaints/{id}/close", new { accepted = false, resolution = "Okuma doğru; sayaç kontrol edildi." }), HttpStatusCode.OK);
        Assert.Equal("Rejected", closed.GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await billing.PostAsJsonAsync($"/complaints/{id}/close", new { accepted = true, resolution = "x" })).StatusCode);

        var notifications = await s.Get($"/notifications?subscriberId={sub.SubscriberId}&kind=ComplaintResolved");
        Assert.Equal(1, notifications.GetProperty("total").GetInt32());

        // After it is closed, a new objection to the same invoice can be opened.
        await Scenario.Json(await rep.PostAsJsonAsync("/complaints", request), HttpStatusCode.Created);
    }
}
