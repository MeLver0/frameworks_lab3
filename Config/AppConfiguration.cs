using Microsoft.Extensions.Configuration;

namespace task3_frameworks.Config;

public static class AppConfiguration
{
    public static readonly Dictionary<string, string> CommandLineSwitchMappings = new()
    {
        ["--mode"] = "App:AppMode",
        ["--origin"] = "App:TrustedOrigins:0",
        ["--read-limit"] = "App:RateLimits:ReadLimitPerMinute",
        ["--create-limit"] = "App:RateLimits:CreateLimitPerMinute",
        ["--default-limit"] = "App:RateLimits:DefaultLimitPerMinute",
        ["--detailed-errors"] = "App:Logging:DetailedErrors"
    };

    public static void Configure(
        ConfigurationManager configuration,
        string contentRootPath,
        string environmentName,
        string[] args)
    {
        configuration.Sources.Clear();
        configuration
            .SetBasePath(contentRootPath)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .AddJsonFile($"appsettings.{environmentName}.json", optional: true, reloadOnChange: true)
            .AddEnvironmentVariables(prefix: "PR3_")
            .AddCommandLine(args, CommandLineSwitchMappings);
    }

    public static AppOptions GetAppOptions(IConfiguration configuration, string[] args)
    {
        var options = configuration
            .GetSection(AppOptions.SectionName)
            .Get<AppOptions>() ?? new AppOptions();

        var commandLineOrigin = GetCommandLineValue(args, "--origin");
        if (!string.IsNullOrWhiteSpace(commandLineOrigin))
        {
            options.TrustedOrigins = [commandLineOrigin];
            return options;
        }

        var environmentOrigins = GetEnvironmentTrustedOrigins();
        if (environmentOrigins.Length > 0)
        {
            options.TrustedOrigins = environmentOrigins;
        }

        return options;
    }

    private static string? GetCommandLineValue(string[] args, string name)
    {
        for (var index = 0; index < args.Length; index++)
        {
            if (args[index] == name && index + 1 < args.Length)
            {
                return args[index + 1];
            }
        }

        return null;
    }

    private static string[] GetEnvironmentTrustedOrigins()
    {
        return Environment
            .GetEnvironmentVariables()
            .Cast<System.Collections.DictionaryEntry>()
            .Where(entry => entry.Key is string key
                && key.StartsWith("PR3_App__TrustedOrigins__", StringComparison.OrdinalIgnoreCase))
            .Select(entry => new
            {
                Index = GetTrustedOriginIndex((string)entry.Key),
                Value = entry.Value?.ToString()
            })
            .Where(entry => entry.Index >= 0 && !string.IsNullOrWhiteSpace(entry.Value))
            .OrderBy(entry => entry.Index)
            .Select(entry => entry.Value!)
            .ToArray();
    }

    private static int GetTrustedOriginIndex(string key)
    {
        var lastSeparator = key.LastIndexOf("__", StringComparison.Ordinal);
        if (lastSeparator < 0)
        {
            return -1;
        }

        var indexText = key[(lastSeparator + 2)..];
        return int.TryParse(indexText, out var index) ? index : -1;
    }
}
