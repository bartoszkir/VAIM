using Marketplace.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Marketplace.Infrastructure;

internal sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title) = exception switch
        {
            EntityNotFoundException   => (StatusCodes.Status404NotFound,            "Not Found"),
            ConflictException         => (StatusCodes.Status409Conflict,             "Conflict"),
            InvalidOperationException => (StatusCodes.Status400BadRequest,           "Bad Request"),
            _                         => (StatusCodes.Status500InternalServerError,  "Internal Server Error")
        };

        if (statusCode >= StatusCodes.Status500InternalServerError)
            logger.LogError(exception,
                "Unhandled exception on {Method} {Path}",
                httpContext.Request.Method, httpContext.Request.Path);
        else
            logger.LogWarning(exception,
                "{Title} on {Method} {Path}: {Message}",
                title, httpContext.Request.Method, httpContext.Request.Path, exception.Message);

        var detail = statusCode >= StatusCodes.Status500InternalServerError
            ? "An unexpected error occurred. Please try again later."
            : exception.Message;

        httpContext.Response.StatusCode = statusCode;
        httpContext.Response.ContentType = "application/problem+json";

        await httpContext.Response.WriteAsJsonAsync(
            new ProblemDetails { Status = statusCode, Title = title, Detail = detail },
            cancellationToken);

        return true;
    }
}
