namespace Kcetas.Meters.Domain;

// Sayacın faz tipi. Veritabanında adıyla durur.
public enum MeterPhase
{
    SinglePhase,  // tek faz (konut)
    ThreePhase    // üç faz (iş yeri, sanayi)
}

// Sayacın yaşam döngüsü. Şimdilik her yeni sayaç depoda başlar; takma/sökme işlemleri
// tüketim noktaları (Subscriptions) gelince eklenecek.
public enum MeterStatus
{
    InStock,         // depoda
    Installed,       // bir tüketim noktasına takılı
    PendingReplace,  // değişim bekliyor
    Removed,         // sökülmüş
    Faulty,          // arızalı
    Retired          // hurdaya ayrılmış / iptal
}
