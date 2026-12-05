namespace Kcetas.Subscriptions;

// Ortamın veri modu (GUV-REQ-03, 7.2): Demo ortamında (staj / eğitim / test) gerçek kişisel veri girilmemeli.
// KCETAS_DATA_MODE = Demo (varsayılan) | Production.
public sealed record DataMode(bool IsDemo)
{
    public const string ConfigKey = "KCETAS_DATA_MODE";

    public static DataMode From(string? value) =>
        new(!string.Equals(value, "Production", StringComparison.OrdinalIgnoreCase));
}
