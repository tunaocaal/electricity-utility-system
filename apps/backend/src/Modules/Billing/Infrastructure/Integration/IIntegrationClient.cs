using Kcetas.Billing.Domain;

namespace Kcetas.Billing.Infrastructure.Integration;

// Sending to external systems (GİB, ERP). The internship project does not really send anything
// (requirement 6.2): MockIntegrationClient imitates it. If a real GİB integrator comes along,
// only a new implementation of this interface is written; the outbox and the worker stay the
// same.
public interface IIntegrationClient
{
    Task<IntegrationResult> SendAsync(IntegrationRequest request, CancellationToken ct);
}

public sealed record IntegrationRequest(
    IntegrationTarget Target, OutboxMessageKind Kind, string IdempotencyKey, Guid CorrelationId, string Payload);

// Transient: is it worth retrying (timeout yes, schema error no).
public sealed record IntegrationResult(bool Success, string? Reference, string? ErrorCode, string? ErrorMessage, bool Transient)
{
    public static IntegrationResult Ok(string reference) => new(true, reference, null, null, false);
    public static IntegrationResult Fail(string code, string message, bool transient) => new(false, null, code, message, transient);
}
