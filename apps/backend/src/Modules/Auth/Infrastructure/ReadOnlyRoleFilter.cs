using Kcetas.Auth.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Kcetas.Auth.Infrastructure;

// Denetçi (Auditor) rolü için genel kural: okuyabilir, değiştiremez. Her controller'a tek tek
// [Authorize] yazmak yerine tüm MVC isteklerinde çalışan bir filtre: unutulan bir uç olmaz.
public sealed class ReadOnlyRoleFilter : IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var request = context.HttpContext.Request;

        if (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method))
        {
            return;
        }

        // Kendi oturumunu yönetebilsin (login, refresh, logout).
        if (request.Path.StartsWithSegments("/auth"))
        {
            return;
        }

        if (context.HttpContext.User.IsInRole(nameof(UserRole.Auditor)))
        {
            context.Result = new ObjectResult("Auditors have read-only access.") { StatusCode = StatusCodes.Status403Forbidden };
        }
    }
}
