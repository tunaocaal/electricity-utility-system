namespace Kcetas.Auth.Domain;

// Password length rules in one place (the register request uses them).
public static class PasswordRules
{
    public const int MinLength = 8;

    // Upper limit: hashing a very long password wastes server time.
    public const int MaxLength = 128;
}
