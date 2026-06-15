using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Options;
using task3_frameworks.Config;

namespace task3_frameworks.Middleware;

public sealed class ErrorHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ErrorHandlingMiddleware> _logger;
    private readonly AppOptions _options;

    public ErrorHandlingMiddleware(
        RequestDelegate next,
        ILogger<ErrorHandlingMiddleware> logger,
        IOptions<AppOptions> options)
    {
        _next = next;
        _logger = logger;
        _options = options.Value;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception exception)
        {
            try
            {
                _logger.LogError(exception, "Unhandled request error.");
            }
            catch
            {
                // Error handling must still return a safe response if a logging sink is unavailable.
            }

            if (context.Response.HasStarted)
            {
                throw;
            }

            var detailedErrors = IsTraining() && _options.Logging.DetailedErrors;
            object payload = detailedErrors
                ? new
                {
                    error = "Unhandled request error.",
                    detail = exception.Message,
                    type = exception.GetType().Name
                }
                : new
                {
                    error = "Internal server error."
                };

            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
            context.Response.ContentType = "application/json";

            await JsonSerializer.SerializeAsync(context.Response.Body, payload);
        }
    }

    private bool IsTraining()
    {
        return string.Equals(_options.AppMode, "Training", StringComparison.OrdinalIgnoreCase);
    }
}
