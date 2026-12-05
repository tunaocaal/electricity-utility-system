namespace Kcetas.Subscriptions;

// The environment's data mode (GUV-REQ-03, 7.2): no real personal data in the Demo environment (internship /
// training / testing). KCETAS_DATA_MODE = Demo (default) | Production.
public sealed record DataMode(bool IsDemo)
{
    public const string ConfigKey = "KCETAS_DATA_MODE";

    public static DataMode From(string? value) =>
        new(!string.Equals(value, "Production", StringComparison.OrdinalIgnoreCase));
}
