using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Kcetas.Auth.Infrastructure.Tokens;

// Generates and hashes refresh token values.
public static class RefreshTokenValues
{
    // 32 random bytes (256 bits): unguessable. base64url so it is safe in URLs.
    public static string Generate() => Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));

    // The value stored and looked up in the database. Unlike passwords no salt
    // is needed: the value is already random and long, so dictionary attacks do
    // not work.
    public static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
