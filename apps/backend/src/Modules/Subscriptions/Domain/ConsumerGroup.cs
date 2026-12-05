namespace Kcetas.Subscriptions.Domain;

// Tüketici grubu: tarifeyi (birim fiyatı) bu belirler. Veritabanında adıyla durur.
public enum ConsumerGroup
{
    Residential,   // mesken
    Commercial,    // ticarethane
    Industrial,    // sanayi
    Agricultural,  // tarımsal sulama
    Lighting       // aydınlatma (sokak lambaları vb.)
}
