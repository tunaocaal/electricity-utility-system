using Kcetas.Billing.Domain;
using Kcetas.Billing.Infrastructure.Persistence;
using Kcetas.Subscriptions.Contracts;
using Kcetas.Subscriptions.Domain;

namespace Kcetas.DevSeed;

// Bellekte demo verisi üretir (veritabanına dokunmaz). Sabit seed: her çalıştırmada aynı veri.
//
// Her abone için: 1 tüketim noktası (Kayseri ilçeleri) + 1 sayaç + 1 aktif sözleşme (2026-01-01'den),
// her ayın başında 1 okuma (ilk endeks + 11 rutin) ve her dönem için 1 onaylı fatura (4-5 kalem).
// Son birkaç fatura bazı abonelerde ödenmemiş: gecikme / kesme adayı raporları dolu görünsün.
// Bütün kayıtlar açıkça demo: soyad ve adreste "[DEMO]", sayaç seri numarası "DEMO-" (GUV-REQ-03).
internal static class DemoGenerator
{
    // Parametre tablosundaki billing.due_days varsayılanı (demo verisi geçmişe dönük, sabit yeterli).
    private const int DemoDueDays = 15;

    public const string Marker = "[DEMO]";

    private static readonly string[] FirstNames = ["Ahmet", "Mehmet", "Ayşe", "Fatma", "Mustafa", "Emine", "Ali", "Hatice", "Hüseyin", "Zeynep", "İbrahim", "Elif", "Hasan", "Merve", "Osman", "Büşra", "Yusuf", "Esra", "Murat", "Selin"];
    private static readonly string[] LastNames = ["Yılmaz", "Kaya", "Demir", "Şahin", "Çelik", "Yıldız", "Yıldırım", "Öztürk", "Aydın", "Özdemir", "Arslan", "Doğan", "Kılıç", "Aslan", "Çetin", "Kara", "Koç", "Kurt", "Özkan", "Şimşek"];
    private static readonly string[] Neighborhoods = ["Sahabiye", "Gevhernesibe", "Mevlana", "Fevzioğlu", "Talas Merkez", "Erciyesevler", "Esenyurt", "Battalgazi", "Hürriyet", "Kocasinan Merkez"];

    public static readonly DateOnly Start = new(2026, 1, 1);
    public const int Months = 11;   // Şubat..Aralık okumaları -> 11 fatura

    public static DemoPlan Generate(int count, int seed)
    {
        var random = new Random(seed);
        var plan = new DemoPlan();
        var nationalIds = new HashSet<string>();
        var tariffs = TariffSeed.All.ToDictionary(t => t.ConsumerGroup);
        var startAt = new DateTimeOffset(Start.ToDateTime(new TimeOnly(9, 0)), TimeSpan.Zero);

        for (var i = 0; i < count; i++)
        {
            var group = random.NextDouble() < 0.85 ? ConsumerGroup.Residential : ConsumerGroup.Commercial;
            var tariff = tariffs[group];

            string tckn;
            do { tckn = NationalId(random); } while (!nationalIds.Add(tckn));

            var subscriber = new DemoSubscriber(Guid.CreateVersion7(), FirstNames[random.Next(FirstNames.Length)],
                $"{LastNames[random.Next(LastNames.Length)]} {Marker}", tckn, $"05{random.Next(30, 60)} {random.Next(100, 999)} {random.Next(10, 99)} {random.Next(10, 99)}");

            var point = new DemoPoint(Guid.CreateVersion7(), 3801 + random.Next(16), Neighborhoods[random.Next(Neighborhoods.Length)],
                $"{random.Next(1, 300)}. Sokak No:{random.Next(1, 120)} {Marker}", group == ConsumerGroup.Residential ? 7.5m : 25m, group);

            var meter = new DemoMeter(Guid.CreateVersion7(), $"DEMO-{i:D7}", point.Id, startAt);

            var subscriptionId = Guid.CreateVersion7();
            var readings = new List<DemoReading>();
            var value = Math.Round((decimal)(random.NextDouble() * 5000), 3);   // sayaç başka yerden gelmiş olabilir: rastgele başlangıç

            readings.Add(new DemoReading(Guid.CreateVersion7(), meter.Id, point.Id, "Initial", value, null, null, startAt));

            var monthly = group == ConsumerGroup.Residential ? 220 : 900;    // kWh/ay ortalaması

            for (var m = 1; m <= Months; m++)
            {
                var at = new DateTimeOffset(Start.AddMonths(m).ToDateTime(new TimeOnly(9 + random.Next(8), random.Next(60))), TimeSpan.Zero);
                // Mevsimsellik: kışın (Ocak-Şubat, Aralık) daha çok tüketim.
                var season = Start.AddMonths(m).Month is 1 or 2 or 12 ? 1.3 : Start.AddMonths(m).Month is 7 or 8 ? 1.15 : 1.0;
                var consumption = Math.Round((decimal)(monthly * season * (0.7 + random.NextDouble() * 0.6)), 3);
                var previous = value;
                value += consumption;
                readings.Add(new DemoReading(Guid.CreateVersion7(), meter.Id, point.Id, "Periodic", value, previous, consumption, at));
            }

            var unpaidFrom = random.NextDouble() < 0.06 ? Months - random.Next(1, 3) : int.MaxValue;   // %6'sının son 1-2 faturası ödenmemiş

            for (var m = 1; m <= Months; m++)
            {
                var start = readings[m - 1];
                var end = readings[m];
                var calculated = InvoiceCalculator.Calculate(end.Consumption!.Value, tariff);
                var issue = DateOnly.FromDateTime(end.ReadAt.UtcDateTime).AddDays(2);
                var paid = m < unpaidFrom;

                plan.Invoices.Add(new DemoInvoice(Guid.CreateVersion7(), subscriptionId, subscriber, point, start.ReadAt, end.ReadAt,
                    end.Consumption.Value, tariff.Id, calculated, issue, issue.AddDays(DemoDueDays), paid, end.Id));

                end.BilledInvoiceId = plan.Invoices[^1].Id;
            }

            plan.Subscribers.Add(subscriber);
            plan.Points.Add(point);
            plan.Meters.Add(meter);
            plan.Subscriptions.Add(new DemoSubscription(subscriptionId, subscriber.Id, point.Id, readings[0]));
            plan.Readings.AddRange(readings);
        }

        return plan;
    }

    // Kontrol haneleri tutan rastgele TCKN (TurkishIds ile doğrulanır).
    private static string NationalId(Random random)
    {
        var d = new int[11];
        d[0] = random.Next(1, 10);
        for (var i = 1; i < 9; i++) d[i] = random.Next(10);
        d[9] = ((d[0] + d[2] + d[4] + d[6] + d[8]) * 7 - (d[1] + d[3] + d[5] + d[7])) % 10;
        if (d[9] < 0) d[9] += 10;
        d[10] = d.Take(10).Sum() % 10;

        var tckn = string.Concat(d);
        return TurkishIds.IsValidNationalId(tckn) ? tckn : throw new InvalidOperationException("Bad national id generator.");
    }
}

internal sealed class DemoPlan
{
    public List<DemoSubscriber> Subscribers { get; } = [];
    public List<DemoPoint> Points { get; } = [];
    public List<DemoMeter> Meters { get; } = [];
    public List<DemoSubscription> Subscriptions { get; } = [];
    public List<DemoReading> Readings { get; } = [];
    public List<DemoInvoice> Invoices { get; } = [];

    public string Summary =>
        $"{Subscribers.Count:N0} abone, {Points.Count:N0} nokta, {Meters.Count:N0} sayaç, {Subscriptions.Count:N0} sözleşme, " +
        $"{Readings.Count:N0} okuma, {Invoices.Count:N0} fatura, {Invoices.Sum(i => i.Calculated.Lines.Count):N0} fatura kalemi " +
        $"-> endeks + fatura = {Readings.Count + Invoices.Count:N0}";
}

internal sealed record DemoSubscriber(Guid Id, string FirstName, string LastName, string NationalId, string Phone);
internal sealed record DemoPoint(Guid Id, int DistrictId, string Neighborhood, string AddressLine, decimal PowerKw, ConsumerGroup Group);
internal sealed record DemoMeter(Guid Id, string Serial, Guid PointId, DateTimeOffset InstalledAt);
internal sealed record DemoSubscription(Guid Id, Guid SubscriberId, Guid PointId, DemoReading StartReading);

internal sealed record DemoReading(Guid Id, Guid MeterId, Guid PointId, string Type, decimal Value, decimal? PreviousValue, decimal? Consumption, DateTimeOffset ReadAt)
{
    public Guid? BilledInvoiceId { get; set; }
}

internal sealed record DemoInvoice(
    Guid Id, Guid SubscriptionId, DemoSubscriber Subscriber, DemoPoint Point, DateTimeOffset PeriodStart, DateTimeOffset PeriodEnd,
    decimal ConsumptionKwh, Guid TariffId, CalculatedInvoice Calculated, DateOnly IssueDate, DateOnly DueDate, bool Paid, Guid EndReadingId);
