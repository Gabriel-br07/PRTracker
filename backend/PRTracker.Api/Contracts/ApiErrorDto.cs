namespace PRTracker.Api.Contracts;

public sealed record ApiErrorDto(
    string Code,
    string Message,
    object? Details = null,
    string? CorrelationId = null
);

