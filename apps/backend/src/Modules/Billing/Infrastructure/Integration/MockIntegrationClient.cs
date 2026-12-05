using System.Collections.Concurrent;
using Kcetas.Billing.Domain;
using Microsoft.Extensions.Logging;

namespace Kcetas.Billing.Infrastructure.Integration;

// GİB / ERP imitation (requirement ENT-05 scenarios). Its behaviour can be changed at
// runtime (POST /integrations/mock/scenario, Development only).
public enum MockScenario
{
    Success,            // kabul
    SchemaError,        // permanent: the document does not match the schema
    RecipientNotFound,  // permanent: the recipient is not registered with GİB
    Timeout,            // transient: retried
    FailTwiceThenOk     // the first 2 attempts per key time out, the 3rd is accepted (to see the retry)
}

// Singleton: the scenario and "keys I have seen" stay in memory for the application's lifetime.
public sealed class MockIntegrationClient(ILogger<MockIntegrationClient> logger) : IIntegrationClient
{
    private readonly ConcurrentDictionary<string, string> _accepted = new();
    private readonly ConcurrentDictionary<string, int> _attempts = new();

    public MockScenario Scenario { get; set; } = MockScenario.Success;

    public Task<IntegrationResult> SendAsync(IntegrationRequest request, CancellationToken ct)
    {
        var attempt = _attempts.AddOrUpdate(request.IdempotencyKey, 1, (_, n) => n + 1);

        logger.LogInformation("Mock {Target} {Kind} correlation={CorrelationId} key={Key} attempt={Attempt} scenario={Scenario}",
            request.Target, request.Kind, request.CorrelationId, request.IdempotencyKey, attempt, Scenario);

        // Duplicate document (ENT-05): if the same key was accepted before, the other side returns the SAME
        // reference again. So "sent but we never got the answer, sent again" does not produce a double invoice.
        if (_accepted.TryGetValue(request.IdempotencyKey, out var existing))
        {
            return Task.FromResult(IntegrationResult.Ok(existing));
        }

        var result = Scenario switch
        {
            MockScenario.SchemaError => IntegrationResult.Fail("SCHEMA_ERROR", "Document does not match the UBL-TR schema.", transient: false),
            MockScenario.RecipientNotFound => IntegrationResult.Fail("RECIPIENT_NOT_FOUND", "Recipient is not registered for e-invoice.", transient: false),
            MockScenario.Timeout => IntegrationResult.Fail("TIMEOUT", "The service did not answer in time.", transient: true),
            MockScenario.FailTwiceThenOk when attempt <= 2 => IntegrationResult.Fail("TIMEOUT", "The service did not answer in time.", transient: true),
            _ => Accept(request)
        };

        return Task.FromResult(result);
    }

    private IntegrationResult Accept(IntegrationRequest request)
    {
        var prefix = request.Target switch
        {
            IntegrationTarget.GibEInvoice => "EF",
            IntegrationTarget.GibEArchive => "EA",
            _ => "ERP"
        };

        var reference = $"{prefix}-{Guid.NewGuid():N}"[..20].ToUpperInvariant();
        _accepted[request.IdempotencyKey] = reference;
        return IntegrationResult.Ok(reference);
    }
}
