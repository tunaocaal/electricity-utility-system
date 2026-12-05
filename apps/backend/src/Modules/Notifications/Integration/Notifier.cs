using Kcetas.Notifications.Contracts;
using Kcetas.Notifications.Domain;
using Kcetas.Notifications.Infrastructure.Persistence;
using Kcetas.Subscriptions.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Kcetas.Notifications.Integration;

// INotifier: asks Subscriptions for the subscriber's contact details, picks the channels, sends (mock) and
// logs. The internship project has no real SMS / email (requirement 7.1: "mock notification log").
internal sealed class Notifier(
    NotificationsDbContext db,
    ISubscriberContacts contacts,
    TimeProvider clock,
    ILogger<Notifier> logger) : INotifier
{
    public async Task<NotifyResult> NotifyAsync(NotificationRequest request, CancellationToken ct)
    {
        var contact = await contacts.FindAsync(request.SubscriberId, ct);

        if (contact is null)
        {
            return new NotifyResult(0, 0);
        }

        var channels = Notification.ChannelsFor(request.Mandatory, contact.Phone, contact.Email, contact.SmsConsent, contact.EmailConsent);
        var keys = channels.Select(c => Notification.Key(request.Kind, request.RelatedId, c)).ToList();

        // Do not send again if already sent (the same warning must not go out as SMS twice).
        var already = await db.Notifications.Where(x => keys.Contains(x.IdempotencyKey)).Select(x => x.IdempotencyKey).ToListAsync(ct);

        var sent = 0;
        var now = clock.GetUtcNow();

        foreach (var channel in channels.Where(c => !already.Contains(Notification.Key(request.Kind, request.RelatedId, c))))
        {
            var recipient = channel == NotificationChannel.Sms ? contact.Phone! : contact.Email!;

            // Mock provider: a log entry instead of a real send.
            logger.LogInformation("Mock {Channel} to subscriber {SubscriberId}: {Kind} {Message}", channel, request.SubscriberId, request.Kind, request.Message);

            db.Notifications.Add(Notification.Sent(request.SubscriberId, request.Kind, channel, request.RelatedId,
                Mask(channel, recipient), request.Message, "MOCK_DELIVERED", now));
            sent++;
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Another request wrote the same notification at the same time: treat it as sent by that one.
            db.ChangeTracker.Clear();
            return new NotifyResult(0, channels.Count);
        }

        return new NotifyResult(sent, already.Count);
    }

    private static string Mask(NotificationChannel channel, string recipient)
    {
        if (channel == NotificationChannel.Email)
        {
            var at = recipient.IndexOf('@');
            return at <= 0 ? "***" : recipient[0] + "***" + recipient[at..];
        }

        var digits = new string(recipient.Where(char.IsAsciiDigit).ToArray());
        return digits.Length <= 2 ? "***" : new string('*', digits.Length - 2) + digits[^2..];
    }
}
