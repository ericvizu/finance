using Finance.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Handlers;

// Converts exceptions thrown anywhere in the request into a ProblemDetails response (RFC 9457),
// so controllers don't need try/catch and every error has the same JSON format
public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetailsService;
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(IProblemDetailsService problemDetailsService, ILogger<GlobalExceptionHandler> logger)
    {
        _problemDetailsService = problemDetailsService;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title, detail) = Map(exception);

        if (status == StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(exception, "Unhandled exception while processing {Method} {Path}",
                httpContext.Request.Method, httpContext.Request.Path);
        }

        httpContext.Response.StatusCode = status;
        return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = detail
            }
        });
    }

    // Maps each known exception type to its HTTP status; anything else is a 500 without internal details
    private static (int Status, string Title, string? Detail) Map(Exception exception) => exception switch
    {
        NotFoundException => (StatusCodes.Status404NotFound, "Resource not found.", exception.Message),
        ConflictException => (StatusCodes.Status409Conflict, "Conflict.", exception.Message),
        UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Unauthorized.", exception.Message),
        ArgumentException => (StatusCodes.Status400BadRequest, "Invalid request.", exception.Message),
        ServiceUnavailableException => (StatusCodes.Status503ServiceUnavailable, "Service unavailable.", exception.Message),
        _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred.", null)
    };
}
