namespace task3_frameworks.Config;

public sealed class SecurityHeadersOptions
{
    public bool EnableSecurityHeaders { get; set; } = true;

    public bool UseNoStoreCache { get; set; } = true;
}
