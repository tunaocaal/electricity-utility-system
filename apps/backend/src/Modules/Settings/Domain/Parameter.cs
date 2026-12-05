using System.Globalization;

namespace Kcetas.Settings.Domain;

// A parameter's definition: its key, default and allowed range. Definitions are in code, VALUES in the table.
public sealed record ParameterDefinition(string Key, decimal Default, decimal Min, decimal Max, bool IsInteger, string Description);

public static class ParameterKeys
{
    public const string DueDays = "billing.due_days";
    public const string DisconnectionWaitBusinessDays = "billing.disconnection_wait_business_days";
    public const string ReconnectionFee = "billing.reconnection_fee";
    public const string HighConsumptionFactor = "readings.high_consumption_factor";
    public const string OutboxMaxAttempts = "integration.outbox_max_attempts";
    public const string RequireFieldPhoto = "workorders.require_photo";
    public const string ComplaintResponseDays = "complaints.response_days";

    public static readonly IReadOnlyList<ParameterDefinition> All =
    [
        new(DueDays, 15, 1, 90, true, "Days from the invoice date to the due date."),
        new(DisconnectionWaitBusinessDays, 5, 1, 30, true, "Business days to wait after the disconnection warning."),
        new(ReconnectionFee, 250, 0, 100_000, false, "Disconnection-reconnection fee (TRY, excluding VAT). Simulation value."),
        new(HighConsumptionFactor, 3, 1.1m, 20, false, "A reading is an anomaly when daily consumption exceeds this multiple of the usual."),
        new(OutboxMaxAttempts, 5, 1, 20, true, "How many times an integration message is attempted before manual intervention."),
        new(RequireFieldPhoto, 0, 0, 1, true, "1: installation, replacement, removal and disconnection work orders need a photo before completion."),
        new(ComplaintResponseDays, 15, 1, 90, true, "Days to answer an objection or complaint. Simulation value.")
    ];

    public static ParameterDefinition? Find(string key) => All.FirstOrDefault(x => x.Key == key);
}

public sealed class Parameter
{
    public const int KeyMaxLength = 100;

    private Parameter() { }

    public string Key { get; private set; } = null!;
    public decimal Value { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }
    public Guid? UpdatedByUserId { get; private set; }

    public static Parameter Create(ParameterDefinition definition) => new() { Key = definition.Key, Value = definition.Default };

    public void Update(ParameterDefinition definition, decimal value, Guid userId, DateTimeOffset now)
    {
        if (definition.Key != Key) throw new ArgumentException("Definition does not belong to this parameter.", nameof(definition));

        if (value < definition.Min || value > definition.Max)
        {
            throw new ArgumentOutOfRangeException(nameof(value), string.Create(CultureInfo.InvariantCulture,
                $"{Key} must be between {definition.Min} and {definition.Max}."));
        }

        if (definition.IsInteger && value != decimal.Truncate(value))
        {
            throw new ArgumentException($"{Key} must be a whole number.", nameof(value));
        }

        Value = value;
        UpdatedAt = now;
        UpdatedByUserId = userId;
    }
}
