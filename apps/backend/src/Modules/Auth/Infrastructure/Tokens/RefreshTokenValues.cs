using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Kcetas.Auth.Infrastructure.Tokens;

// Refresh token değerini üretir ve özetler.
public static class RefreshTokenValues
{
    // 32 rastgele bayt (256 bit): tahmin edilemez. URL'de sorun çıkarmasın diye base64url.
    public static string Generate() => Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));

    // Veritabanında aranan/saklanan değer. Şifreden farklı olarak salt gerekmez:
    // değer zaten rastgele ve uzun, sözlük saldırısı işe yaramaz.
    public static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
