using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

// Controller'ların yakalamadığı her hata buraya gelir ve RFC 9457 ProblemDetails olarak döner.
// Domain kuralları normalde controller'da 400/409'a çevriliyor; buraya kaçan kural ihlali de 500 değil
// anlamlı bir koda dönüşsün. Gerçekten beklenmeyen hatada iç ayrıntı dışarı verilmez (sadece traceId):
// geliştirme ortamında ayrıntı eklenir.
internal sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetails,
    IHostEnvironment environment,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, title) = exception switch
        {
            ArgumentException => (StatusCodes.Status400BadRequest, "The request breaks a business rule."),
            InvalidOperationException => (StatusCodes.Status409Conflict, "The request conflicts with the current state."),
            UnauthorizedAccessException => (StatusCodes.Status403Forbidden, "Not allowed."),
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } }
                => (StatusCodes.Status409Conflict, "The record already exists or was changed at the same time."),
            BadHttpRequestException bad => (bad.StatusCode, "Bad request."),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred.")
        };

        if (status >= 500)
        {
            logger.LogError(exception, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);
        }
        else
        {
            logger.LogWarning("{Type} mapped to {Status} for {Method} {Path}: {Message}",
                exception.GetType().Name, status, context.Request.Method, context.Request.Path, exception.Message);
        }

        context.Response.StatusCode = status;

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            // 4xx'te mesaj kullanıcıya yöneliktir (kural ihlali); 500'de ayrıntı sadece geliştirmede.
            Detail = status < 500 || environment.IsDevelopment() ? exception.Message : null
        };

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = problem, Exception = exception });
    }
}
