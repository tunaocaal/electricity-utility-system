using System.Globalization;
using System.Text;
using Kcetas.Subscriptions.Contracts;

namespace Kcetas.Subscriptions.Domain;

// ABN-REQ-05: contract document (MOCK document, plain text). Not a real retail sales contract text; it
// shows that the information going into the contract is combined correctly. Pure function: testable.
public static class ContractDocument
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    public sealed record Data(
        Subscription Subscription, Subscriber Subscriber, ConsumptionPoint Point, string DistrictName, DateTimeOffset GeneratedAt);

    public static string FileName(Subscription subscription) => $"sozlesme-{subscription.Number}.txt";

    public static string Render(Data d)
    {
        var s = d.Subscription;
        var a = d.Subscriber;
        var p = d.Point;
        var text = new StringBuilder();

        void Line(string value = "") => text.Append(value).Append('\n');
        void Field(string label, string? value) => Line($"{label,-26}: {value ?? "-"}");

        if (a.IsSynthetic)
        {
            Line("*** DEMO - SENTETİK VERİ - GEÇERSİZ BELGE ***");
            Line();
        }

        Line("ELEKTRİK PERAKENDE SATIŞ SÖZLEŞMESİ (MOCK)");
        Line("Bu belge staj projesinde üretilmiş örnek çıktıdır; hukuki geçerliliği yoktur.");
        Line(new string('=', 60));
        Field("Sözleşme No", s.Number.ToString(Tr));
        Field("Sözleşme Durumu", StatusText(s.Status));
        Field("Başlangıç Tarihi", s.StartDate.ToString("dd.MM.yyyy", Tr));
        if (s.EndDate is { } end) Field("Bitiş Tarihi", end.ToString("dd.MM.yyyy", Tr));
        Line();

        Line("ABONE");
        Field("Abone No", a.Number.ToString(Tr));
        Field("Abone Tipi", a.Type == SubscriberType.Individual ? "Gerçek kişi" : "Tüzel kişi");
        Field(a.Type == SubscriberType.Individual ? "Ad Soyad" : "Unvan", a.DisplayName);
        Field(a.Type == SubscriberType.Individual ? "T.C. Kimlik No" : "Vergi No", a.Type == SubscriberType.Individual ? a.NationalId : a.TaxNumber);
        Field("Telefon", a.Phone);
        Field("E-posta", a.Email);
        Field("Yazışma Adresi", a.MailingAddress);
        Line();

        Line("TÜKETİM NOKTASI");
        Field("Tekil Kod", p.UniqueCode);
        Field("Adres", Address(p, d.DistrictName));
        Field("Tüketici Grubu", GroupText(p.ConsumerGroup));
        Field("Bağlantı Gücü", string.Create(Tr, $"{p.ConnectionPowerKw:0.##} kW"));
        Line();

        Line("MALİ BİLGİLER");
        Field("Güvence Bedeli", string.Create(Tr, $"{s.SecurityDeposit:N2} TL"));
        Field("Güvence Ödeme Tarihi", s.DepositPaidAt?.ToString("dd.MM.yyyy", Tr));
        Field("Başlangıç Endeksi", s.StartReadingValue?.ToString("0.###", Tr));
        Line();

        Line("İLETİŞİM İZİNLERİ");
        Field("SMS", a.SmsConsent ? "Evet" : "Hayır");
        Field("E-posta", a.EmailConsent ? "Evet" : "Hayır");
        Line(new string('=', 60));
        Line($"Belge oluşturma zamanı: {d.GeneratedAt.ToOffset(TimeSpan.FromHours(3)):dd.MM.yyyy HH:mm} (TSİ)");
        Line();
        Line("Abone İmza: ____________________      Şirket Yetkilisi: ____________________");

        return text.ToString();
    }

    private static string Address(ConsumptionPoint p, string district)
    {
        var parts = new List<string> { p.Neighborhood, p.AddressLine };
        if (p.BuildingNo is { } b) parts.Add($"No: {b}");
        if (p.UnitNo is { } u) parts.Add($"Daire: {u}");
        parts.Add(district);
        return string.Join(", ", parts);
    }

    private static string StatusText(SubscriptionStatus status) => status switch
    {
        SubscriptionStatus.AwaitingDeposit => "Güvence bekliyor",
        SubscriptionStatus.AwaitingActivation => "Aktivasyon bekliyor",
        SubscriptionStatus.Active => "Aktif",
        SubscriptionStatus.Suspended => "Askıda",
        SubscriptionStatus.Terminated => "Feshedildi",
        _ => status.ToString()
    };

    private static string GroupText(ConsumerGroup group) => group switch
    {
        ConsumerGroup.Residential => "Mesken",
        ConsumerGroup.Commercial => "Ticarethane",
        ConsumerGroup.Industrial => "Sanayi",
        ConsumerGroup.Agricultural => "Tarımsal sulama",
        ConsumerGroup.Lighting => "Aydınlatma",
        _ => group.ToString()
    };
}
