using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Kcetas.IntegrationTests;

[Collection(ApiCollection.Name)]
public class DocumentTests(ApiFixture api)
{
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46];

    public static Task<HttpResponseMessage> Upload(HttpClient client, string ownerType, Guid ownerId, string kind, byte[] content, string fileName = "photo.jpg")
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent(ownerType), "ownerType" },
            { new StringContent(ownerId.ToString()), "ownerId" },
            { new StringContent(kind), "kind" }
        };
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(file, "file", fileName);
        return client.PostAsync("/documents", form);
    }

    [Fact]
    public async Task Upload_list_and_download_with_rules()
    {
        var admin = await api.AdminAsync();
        var s = new Scenario(admin);
        var (tech, techId) = await api.UserAsync("MeterReader");
        var sub = await s.ActiveSubscriptionAsync(techId);

        // A non-existent owner, a disallowed type and a manually uploaded contract are rejected.
        Assert.Equal(HttpStatusCode.NotFound, (await Upload(tech, "WorkOrder", Guid.NewGuid(), "MeterPhoto", Jpeg)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Upload(tech, "WorkOrder", sub.InstallationWorkOrderId, "MeterPhoto", [0x4D, 0x5A, 0x90, 0x00], "x.exe")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Upload(admin, "Subscriber", sub.SubscriberId, "Contract", Jpeg)).StatusCode);

        var photo = await Scenario.Json(await Upload(tech, "WorkOrder", sub.InstallationWorkOrderId, "MeterPhoto", Jpeg), HttpStatusCode.Created);
        Assert.Equal("image/jpeg", photo.GetProperty("contentType").GetString());

        var list = await Scenario.Json(await tech.GetAsync($"/documents?ownerType=WorkOrder&ownerId={sub.InstallationWorkOrderId}"), HttpStatusCode.OK);
        Assert.Equal(1, list.GetArrayLength());

        var download = await tech.GetAsync($"/documents/{photo.GetProperty("id").GetGuid()}/content");
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal(Jpeg, await download.Content.ReadAsByteArrayAsync());

        // An identity document is personal data: a meter reader cannot download it, a customer representative can.
        var identity = await Scenario.Json(await Upload(admin, "Subscriber", sub.SubscriberId, "IdentityDocument", "%PDF-1.4 demo"u8.ToArray(), "kimlik.pdf"), HttpStatusCode.Created);
        var identityUrl = $"/documents/{identity.GetProperty("id").GetGuid()}/content";
        Assert.Equal(HttpStatusCode.Forbidden, (await tech.GetAsync(identityUrl)).StatusCode);
        var (rep, _) = await api.UserAsync("CustomerRepresentative");
        Assert.Equal(HttpStatusCode.OK, (await rep.GetAsync(identityUrl)).StatusCode);
    }

    [Fact]
    public async Task Field_photo_rule_blocks_completion_without_a_photo()
    {
        var admin = await api.AdminAsync();
        var s = new Scenario(admin);
        var (tech, techId) = await api.UserAsync("MeterReader");
        var sub = await s.ActiveSubscriptionAsync(techId);

        await Scenario.Json(await admin.PutAsJsonAsync("/parameters/workorders.require_photo", new { value = 1 }), HttpStatusCode.OK);
        try
        {
            var wo = sub.InstallationWorkOrderId;
            await Scenario.Json(await tech.PostAsJsonAsync($"/work-orders/{wo}/start", new { }), HttpStatusCode.OK);
            var complete = new { newMeterId = sub.MeterId, sealNumber = "MH-1", initialReading = 100 };

            var blocked = await Scenario.Json(await tech.PostAsJsonAsync($"/work-orders/{wo}/complete", complete), HttpStatusCode.BadRequest);
            Assert.True(blocked.GetProperty("errors").TryGetProperty("Photo", out _));

            await Scenario.Json(await Upload(tech, "WorkOrder", wo, "MeterPhoto", Jpeg), HttpStatusCode.Created);
            await Scenario.Json(await tech.PostAsJsonAsync($"/work-orders/{wo}/complete", complete), HttpStatusCode.OK);
        }
        finally
        {
            await admin.PutAsJsonAsync("/parameters/workorders.require_photo", new { value = 0 });
        }
    }
}

[Collection(ApiCollection.Name)]
public class ContractDocumentTests(ApiFixture api)
{
    [Fact]
    public async Task Contract_document_is_generated_archived_and_personal()
    {
        var admin = await api.AdminAsync();
        var s = new Scenario(admin);
        var (tech, techId) = await api.UserAsync("MeterReader");
        var sub = await s.ActiveSubscriptionAsync(techId);
        await sub.CompleteAsync(tech);

        var (officer, _) = await api.UserAsync("ContractOfficer");
        Assert.Equal(HttpStatusCode.Forbidden, (await tech.PostAsJsonAsync($"/subscriptions/{sub.SubscriptionId}/contract-document", new { })).StatusCode);

        var created = await Scenario.Json(await officer.PostAsJsonAsync($"/subscriptions/{sub.SubscriptionId}/contract-document", new { }), HttpStatusCode.Created);
        var text = await officer.GetStringAsync(created.GetProperty("downloadUrl").GetString());

        Assert.Contains("ELEKTRİK PERAKENDE SATIŞ SÖZLEŞMESİ", text);
        Assert.Contains("Aktif", text);
        Assert.Contains("DEMO - SENTETİK VERİ", text);

        var archived = await Scenario.Json(await officer.GetAsync($"/documents?ownerType=Subscription&ownerId={sub.SubscriptionId}"), HttpStatusCode.OK);
        Assert.Equal("Contract", archived[0].GetProperty("kind").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, (await tech.GetAsync(created.GetProperty("downloadUrl").GetString())).StatusCode);
    }
}
