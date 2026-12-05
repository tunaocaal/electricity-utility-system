using Kcetas.Billing.Domain;

namespace Kcetas.Billing.Features;

public sealed record InvoiceLineResponse(int Order, InvoiceLineType Type, string Description, decimal Quantity, decimal UnitPrice, decimal Amount);

public sealed record InvoiceResponse(
    Guid Id,
    string Number,
    InvoiceStatus Status,
    InvoiceIntegrationStatus IntegrationStatus,
    string? GibReference,
    Guid SubscriptionId,
    long SubscriptionNumber,
    Guid SubscriberId,
    string SubscriberName,
    Guid ConsumptionPointId,
    string UniqueCode,
    DateTimeOffset PeriodStartAt,
    DateTimeOffset PeriodEndAt,
    decimal ConsumptionKwh,
    decimal Subtotal,
    decimal TaxTotal,
    decimal Total,
    decimal PaidAmount,
    decimal Remaining,
    PaymentStatus PaymentStatus,
    DateTimeOffset? DisconnectionWarningSentAt,
    DateOnly IssueDate,
    DateOnly DueDate,
    Guid TariffRateId,
    IReadOnlyList<InvoiceLineResponse> Lines,
    IReadOnlyList<Guid> ReadingIds,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ApprovedAt,
    DateTimeOffset? CancelledAt,
    string? CancellationReason)
{
    public static InvoiceResponse From(Invoice i) => new(
        i.Id, i.Number, i.Status, i.IntegrationStatus, i.GibReference, i.SubscriptionId, i.SubscriptionNumber, i.SubscriberId, i.SubscriberName,
        i.ConsumptionPointId, i.UniqueCode, i.PeriodStartAt, i.PeriodEndAt, i.ConsumptionKwh,
        i.Subtotal, i.TaxTotal, i.Total, i.PaidAmount, i.Remaining, i.PaymentStatus, i.DisconnectionWarningSentAt, i.IssueDate, i.DueDate, i.TariffRateId,
        i.Lines.OrderBy(l => l.Order).Select(l => new InvoiceLineResponse(l.Order, l.Type, l.Description, l.Quantity, l.UnitPrice, l.Amount)).ToList(),
        i.Readings.Select(r => r.ReadingId).ToList(),
        i.CreatedAt, i.ApprovedAt, i.CancelledAt, i.CancellationReason);
}
