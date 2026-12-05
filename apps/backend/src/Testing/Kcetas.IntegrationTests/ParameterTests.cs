using System.Net;
using System.Net.Http.Json;

namespace Kcetas.IntegrationTests;

// Requirement 10.2: changing a parameter changes behaviour without changing code.
[Collection(ApiCollection.Name)]
public class ParameterTests(ApiFixture api)
{
    [Fact]
    public async Task Only_admin_changes_parameters_within_range()
    {
        var (billing, _) = await api.UserAsync("BillingSpecialist");
        Assert.Equal(HttpStatusCode.OK, (await billing.GetAsync("/parameters")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await billing.PutAsJsonAsync("/parameters/billing.due_days", new { value = 20 })).StatusCode);

        var admin = await api.AdminAsync();
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync("/parameters/billing.due_days", new { value = 0 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync("/parameters/billing.due_days", new { value = 10.5 })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PutAsJsonAsync("/parameters/unknown.key", new { value = 1 })).StatusCode);
    }

    [Fact]
    public async Task Due_days_come_from_the_parameter_table()
    {
        var admin = await api.AdminAsync();
        var s = new Scenario(admin);
        var (tech, techId) = await api.UserAsync("MeterReader");
        var sub = await s.ActiveSubscriptionAsync(techId);
        await sub.CompleteAsync(tech);

        await Scenario.Json(await admin.PutAsJsonAsync("/parameters/billing.due_days", new { value = 30 }), HttpStatusCode.OK);
        try
        {
            var invoice = await s.Get($"/invoices/{await sub.BillAsync(250)}");
            var issue = DateOnly.Parse(invoice.GetProperty("issueDate").GetString()!);
            var due = DateOnly.Parse(invoice.GetProperty("dueDate").GetString()!);
            Assert.Equal(30, due.DayNumber - issue.DayNumber);
        }
        finally
        {
            await admin.PutAsJsonAsync("/parameters/billing.due_days", new { value = 15 });
        }
    }
}
