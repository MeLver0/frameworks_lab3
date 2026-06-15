using Microsoft.Extensions.Options;
using task3_frameworks.Config;

namespace task3_frameworks.Middleware;

public sealed class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;
    private readonly AppOptions _options;

    public SecurityHeadersMiddleware(RequestDelegate next, IOptions<AppOptions> options)
    {
        _next = next;
        _options = options.Value;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (_options.SecurityHeaders.EnableSecurityHeaders)
        {
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers["X-Content-Type-Options"] = "nosniff";
                headers["X-Frame-Options"] = "DENY";
                headers["Content-Security-Policy"] = "default-src 'self'";

                if (_options.SecurityHeaders.UseNoStoreCache)
                {
                    headers["Cache-Control"] = "no-store, max-age=0";
                    headers["Pragma"] = "no-cache";
                }

                return Task.CompletedTask;
            });
        }

        await _next(context);
    }
}
