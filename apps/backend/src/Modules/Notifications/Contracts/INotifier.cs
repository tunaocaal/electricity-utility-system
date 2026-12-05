namespace Kcetas.Notifications.Contracts;

public enum NotificationKind
{
    DisconnectionWarning,   // past the due date: disconnection warning (mandatory notice)
    PaymentReceived,        // payment received
    EnergyRestored,         // debt settled, power restored
    ComplaintResolved       // objection / complaint concluded (mandatory notice)
}

// For other modules to send notifications to subscribers.
public interface INotifier
{
    // Mandatory: a legal / operational mandatory notice (such as a disconnection warning): no consent is
    // needed, an SMS goes to the phone. Otherwise it only goes through the channels the subscriber consented
    // to. RelatedId: the subject of the notice (invoice, work order). A second notice is not sent for the same
    // kind + subject + channel.
    Task<NotifyResult> NotifyAsync(NotificationRequest request, CancellationToken ct);
}

public sealed record NotificationRequest(Guid SubscriberId, NotificationKind Kind, Guid RelatedId, string Message, bool Mandatory);

// Sent: number of channels used (0 = no contact details / consent).
public sealed record NotifyResult(int Sent, int AlreadySent);
