using System.Net;
using System.Text.Json;

namespace Eiphorus_Airlines.Middleware;

/// <summary>
/// Global hata yakalama middleware'i.
/// Tüm unhandled exception'ları yakalar ve tutarlı JSON yanıt döndürür.
/// </summary>
public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next   = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception: {Message}", ex.Message);
            await HandleExceptionAsync(context, ex);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, message) = exception switch
        {
            UnauthorizedAccessException  => (HttpStatusCode.Unauthorized,  exception.Message),
            KeyNotFoundException         => (HttpStatusCode.NotFound,      exception.Message),
            ArgumentException            => (HttpStatusCode.BadRequest,    exception.Message),
            InvalidOperationException    => (HttpStatusCode.BadRequest,    exception.Message),
            // Never expose raw SQL exceptions, stack traces, or internal errors to users
            _ => (HttpStatusCode.InternalServerError, "An unexpected error occurred. Please try again later.")
        };

        context.Response.ContentType = "application/json";
        context.Response.StatusCode  = (int)statusCode;

        var result = JsonSerializer.Serialize(new
        {
            statusCode = (int)statusCode,
            message,
            timestamp  = DateTime.UtcNow
        });

        return context.Response.WriteAsync(result);
    }
}
