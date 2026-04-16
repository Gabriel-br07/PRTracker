using System.Net;
using PRTracker.Api.Contracts;

namespace PRTracker.Api.Middleware;

public sealed class ApiExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ApiExceptionMiddleware> _logger;

    public ApiExceptionMiddleware(RequestDelegate next, ILogger<ApiExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task Invoke(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            var correlationId = context.Items.TryGetValue(CorrelationIdMiddleware.HeaderName, out var v)
                ? v as string
                : null;

            _logger.LogError(ex, "Unhandled exception. correlation_id={CorrelationId}", correlationId);

            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
            context.Response.ContentType = "application/json";

            var dto = new ApiErrorDto(
                Code: "internal_error",
                Message: "Unexpected error.",
                Details: null,
                CorrelationId: correlationId
            );

            await context.Response.WriteAsJsonAsync(dto);
        }
    }
}

