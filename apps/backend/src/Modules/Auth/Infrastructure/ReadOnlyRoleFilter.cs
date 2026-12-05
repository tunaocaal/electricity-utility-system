using Kcetas.Auth.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Kcetas.Auth.Infrastructure;

// A general rule for the Auditor role: can read, cannot change. Instead of writing
// [Authorize] on every controller, a filter that runs on every MVC request: no endpoint is
// forgotten.
public sealed class ReadOnlyRoleFilter : IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var request = context.HttpContext.Request;

        if (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method))
        {
            return;
        }

        // Can still manage their own session (login, refresh, logout).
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
