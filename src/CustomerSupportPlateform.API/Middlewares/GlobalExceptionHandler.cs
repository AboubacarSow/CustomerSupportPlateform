using CustomerSupportPlateform.Domain.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace CustomerSupportPlateform.API.Middlewares;


public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception,
        CancellationToken cancellationToken)
    {
        var (status, title, detail) = exception switch
        {
            ArgumentNullException => (StatusCodes.Status400BadRequest, "Bad request", exception.Message),
            ArgumentException => (StatusCodes.Status400BadRequest, "Bad request", exception.Message),
            ValidationException => (StatusCodes.Status400BadRequest, "Validation failed", exception.Message),
            NotFoundException => (StatusCodes.Status404NotFound, "Not found", exception.Message),
            InvalidCredentialsException => (StatusCodes.Status401Unauthorized, "Unauthorized", exception.Message),
            FileUploadedExtensionException => (StatusCodes.Status400BadRequest, "Unsupported file", exception.Message),
            InvalidOperationException => (StatusCodes.Status409Conflict, "Conflict", exception.Message),
            NotSupportedException => (StatusCodes.Status415UnsupportedMediaType, "Unsupported media type",
                exception.Message),
            EmbeddingGenerationException => (StatusCodes.Status503ServiceUnavailable, "Embedding provider unavailable",
                "The embedding provider is unavailable. Please try again later."),
            ChatCompletionException => (StatusCodes.Status503ServiceUnavailable, "Chat provider unavailable",
                "The chat provider is unavailable. Please try again later."),
            _ => (StatusCodes.Status500InternalServerError, "Internal server error",
                "An unexpected error occurred. Please try again later.")
        };

        if (status >= 500)
            logger.LogError(exception, "Unhandled exception on {Method} {Path} (trace {TraceId})",
                httpContext.Request.Method, httpContext.Request.Path, httpContext.TraceIdentifier);
        else
            logger.LogWarning("Handled {ExceptionType}: {Message} (trace {TraceId})",
                exception.GetType().Name, exception.Message, httpContext.TraceIdentifier);

        // Never leak internal exception messages on 5xx.
        var problem = new ProblemDetails
        {
            Title = title,
            Detail = detail,
            Status = status,
            Type = exception.HelpLink,
            Instance = httpContext.Request.Path
        };
        problem.Extensions["traceId"] = httpContext.TraceIdentifier;

        httpContext.Response.StatusCode = status;
        httpContext.Response.ContentType = "application/problem+json";
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }
}
