namespace Kcetas.Subscriptions.Contracts;

// Tüketici grubu: tarifeyi (birim fiyatı) bu belirler. Veritabanında adıyla durur.
// Contracts'ta: Subscriptions'ın ve tarifeyi buna göre seçen Billing'in ortak sözlüğü.
public enum ConsumerGroup
{
    Residential,   // mesken
    Commercial,    // ticarethane
    Industrial,    // sanayi
    Agricultural,  // tarımsal sulama
    Lighting       // aydınlatma (sokak lambaları vb.)
}
