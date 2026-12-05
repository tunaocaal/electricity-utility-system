namespace Kcetas.Settings.Contracts;

// Requirement 10.2: operating parameters are read from the parameter table, not from code. Modules
// use this contract; Admin changes the values with PUT /parameters/{key}.
public sealed record SystemParameters(
    int DueDays,                        // days from the invoice date to the due date
    int DisconnectionWaitBusinessDays,  // business days to wait after the disconnection warning
    decimal ReconnectionFee,            // disconnection-reconnection fee (TRY, excluding VAT)
    decimal HighConsumptionFactor,      // anomaly when daily consumption exceeds this multiple of the average
    int OutboxMaxAttempts,              // how many times an integration message is attempted at most
    bool RequireFieldPhoto,             // installation/replacement/removal/disconnection work orders cannot be completed without a photo
    int ComplaintResponseDays);         // maximum days to answer an objection / complaint

public interface ISystemParameters
{
    Task<SystemParameters> GetAsync(CancellationToken ct = default);
}
