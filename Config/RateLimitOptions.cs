namespace task3_frameworks.Config;

public sealed class RateLimitOptions
{
    public int ReadLimitPerMinute { get; set; } = 60;

    public int CreateLimitPerMinute { get; set; } = 20;

    public int DefaultLimitPerMinute { get; set; } = 30;
}
