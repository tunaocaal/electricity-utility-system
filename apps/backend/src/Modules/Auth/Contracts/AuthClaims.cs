using System.Security.Claims;

namespace Kcetas.Auth.Contracts;

// Auth modülünün dışarıya açtığı tek şey: token'daki bilgiyi okumanın yolu.
// Diğer modüller (Meters, ...) "sub" claim'inin adını ya da biçimini bilmek zorunda kalmaz;
// Auth bunu değiştirirse sadece burası değişir.
public static class AuthClaims
{
    // Token'a kullanıcının Id'sinin yazıldığı claim (JWT standardı: "subject").
    public const string UserId = "sub";

    // Giriş yapmış kullanıcının Id'si; token yoksa ya da bozuksa null.
    public static Guid? GetUserId(this ClaimsPrincipal user)
    {
        return Guid.TryParse(user.FindFirst(UserId)?.Value, out var id) ? id : null;
    }
}
