namespace Kcetas.Subscriptions.Contracts;

// Consumer group: determines the tariff (unit price). Stored by name in the database.
// In Contracts: the shared vocabulary of Subscriptions and of Billing, which picks the
// tariff by it.
public enum ConsumerGroup
{
    Residential,   // mesken
    Commercial,    // commercial
    Industrial,    // industrial
    Agricultural,  // agricultural irrigation
    Lighting       // lighting (street lights etc.)
}
