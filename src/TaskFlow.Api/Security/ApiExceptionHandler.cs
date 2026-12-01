using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Application.Auth;
using TaskFlow.Application.Tasks;

namespace TaskFlow.Api.Security;

public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title, detail, field) = exception switch
        {
            TaskValidationException validation => (StatusCodes.Status400BadRequest, "Validation failed", validation.Message, validation.Field),
            AuthValidationException validation => (StatusCodes.Status400BadRequest, "Validation failed", validation.Message, validation.Field),
            EmailAlreadyRegisteredException => (StatusCodes.Status409Conflict, "Email already registered", exception.Message, (string?)null),
            _ => (StatusCodes.Status500InternalServerError, "Unexpected error", "An unexpected error occurred.", (string?)null)
        };

        if (status == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Unhandled API exception for {Path}", context.Request.Path);

        context.Response.StatusCode = status;
        var problem = new ProblemDetails { Status = status, Title = title, Detail = detail, Instance = context.Request.Path };
        if (field is not null) problem.Extensions["errors"] = new Dictionary<string, string[]> { [field] = [detail] };
        await context.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }
}
