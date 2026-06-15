namespace task3_frameworks.Config;

public sealed class AppOptions
{
    public const string SectionName = "App";

    public string AppMode { get; set; } = "Training";

    public string[] TrustedOrigins { get; set; } = [];

    public RateLimitOptions RateLimits { get; set; } = new();

    public SecurityHeadersOptions SecurityHeaders { get; set; } = new();

    public LoggingOptions Logging { get; set; } = new();
}
