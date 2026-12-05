namespace Kcetas.Meters.Domain;

// Okuma tipi (gereksinim 5.1.1): faturaya etkisi farklı.
public enum ReadingType
{
    Initial,        // ilk okuma: yeni sözleşme / sayaç bağlama başlangıcı (baz endeks)
    Periodic,       // rutin dönem okuması
    Final,          // son okuma: fesih, sökme öncesi
    Disconnection,  // kesme anındaki endeks
    MeterChange     // sayaç değişimi (eski sayacın son / yeni sayacın ilk endeksi)
}

// Okumanın nereden geldiği.
public enum ReadingSource
{
    Manual,   // saha personeli
    Remote    // OSOS (otomatik sayaç okuma sistemi) benzeri uzaktan okuma
}

// Okuma durumu (gereksinim 3.1). Faturaya sadece Approved okumalar girer.
public enum ReadingStatus
{
    PendingReview,  // anomali var: bir yetkili bakmalı
    Approved,       // faturaya esas alınabilir
    Rejected,       // hatalı okuma: hiçbir hesaba girmez
    Billed          // faturaya aktarıldı (faturalama modülü işaretler)
}

// Sayaç okunamadıysa nedeni (o zaman Value boştur).
public enum UnreadableReason
{
    PremisesLocked,   // kapı/bina kilitli, kimse yok
    NoAccess,         // sayaca ulaşılamıyor (pano kapalı, yüksekte...)
    MeterDamaged,     // sayaç kırık / ekranı okunmuyor
    DangerousAnimal,  // köpek vb.
    Other
}
