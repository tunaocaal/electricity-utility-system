using Kcetas.Notifications.Domain;

namespace Kcetas.Notifications.Tests.Domain;

public class ChannelTests
{
    [Fact]
    public void A_mandatory_notice_goes_by_sms_even_without_consent()
    {
        Assert.Equal([NotificationChannel.Sms], Notification.ChannelsFor(mandatory: true, "0532 000 00 00", null, smsConsent: false, emailConsent: false));
    }

    [Fact]
    public void An_optional_notice_respects_consent()
    {
        Assert.Empty(Notification.ChannelsFor(false, "0532 000 00 00", "a@b.com", smsConsent: false, emailConsent: false));
        Assert.Equal([NotificationChannel.Sms, NotificationChannel.Email],
            Notification.ChannelsFor(false, "0532 000 00 00", "a@b.com", smsConsent: true, emailConsent: true));
    }

    [Fact]
    public void Email_always_needs_consent_and_an_address()
    {
        Assert.Equal([NotificationChannel.Sms], Notification.ChannelsFor(true, "0532", "a@b.com", false, emailConsent: false));
        Assert.Equal([NotificationChannel.Sms], Notification.ChannelsFor(true, "0532", null, false, emailConsent: true));
    }

    [Fact]
    public void The_key_is_kind_subject_and_channel()
    {
        var id = Guid.CreateVersion7();
        Assert.Equal($"DisconnectionWarning:{id:N}:Sms",
            Notification.Key(Kcetas.Notifications.Contracts.NotificationKind.DisconnectionWarning, id, NotificationChannel.Sms));
    }
}
