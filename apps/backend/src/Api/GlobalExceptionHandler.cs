using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

// Every exception the controllers do not catch ends up here and is returned as RFC 9457
// ProblemDetails. Controllers normally turn domain rule violations into 400/409; a rule violation that
// slips through should also map to a meaningful code, not 500. For a truly unexpected error no
// internal detail leaks out (only the traceId); in development the detail is included.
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
            // For 4xx the message is meant for the user (a rule violation); for 500 the detail is shown in development only.
            Detail = status < 500 || environment.IsDevelopment() ? exception.Message : null
        };

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = problem, Exception = exception });
    }
}
