namespace Kcetas.Auth.Domain;

// Kullanıcının rolü (gereksinim 2.1 aktörleri). Veritabanında ve token'da adıyla durur.
// Hangi rolün neyi yapabileceği tek yerde: AuthModule'deki politikalar (AuthPolicies).
public enum UserRole
{
    Admin,                   // her şey (kullanıcı yönetimi dahil)
    Staff,                   // genel personel: temel kayıt işlemleri
    CustomerRepresentative,  // müşteri temsilcisi: abone / tüketim noktası / sözleşme başvurusu
    ContractOfficer,         // sözleşme yetkilisi: sözleşme onayı, güvence
    MeterReader,             // sayaç okuma personeli: okuma, saha iş emri sonucu
    FieldSupervisor,         // saha operasyon amiri: iş emri atama / iptal
    BillingSpecialist,       // faturalama uzmanı: tarife, fatura onay/iptal, okuma doğrulama
    IntegrationAdmin,        // entegrasyon / BT yöneticisi: outbox izleme, tekrar deneme
    Auditor                  // denetçi: her şeyi okur, hiçbir şeyi değiştiremez
}
