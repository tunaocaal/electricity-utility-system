namespace Kcetas.Auth.Domain;

// Şifre uzunluk kuralları tek yerde (kayıt isteği bunları kullanır).
public static class PasswordRules
{
    public const int MinLength = 8;

    // Üst sınır: çok uzun bir şifreyi hash'lemek sunucuyu boşuna yorar.
    public const int MaxLength = 128;
}
