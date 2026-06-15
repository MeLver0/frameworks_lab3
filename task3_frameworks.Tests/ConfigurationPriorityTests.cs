using Microsoft.Extensions.Configuration;
using task3_frameworks.Config;

namespace task3_frameworks.Tests;

public sealed class ConfigurationPriorityTests
{
    [Fact]
    public void AppsettingsValueIsRead()
    {
        using var environment = new ConfigurationTestEnvironment();

        environment.WriteAppsettings("Training", 60);

        var options = environment.BuildOptions(args: []);

        Assert.Equal("Training", options.AppMode);
        Assert.Equal(60, options.RateLimits.ReadLimitPerMinute);
    }

    [Fact]
    public void EnvironmentVariablesOverrideAppsettings()
    {
        using var environment = new ConfigurationTestEnvironment();

        environment.WriteAppsettings("Training", 60);

        using var _ = EnvironmentVariableScope.Set(new Dictionary<string, string?>
        {
            ["PR3_App__AppMode"] = "Production",
            ["PR3_App__TrustedOrigins__0"] = "https://example.com",
            ["PR3_App__RateLimits__ReadLimitPerMinute"] = "30",
            ["PR3_App__RateLimits__CreateLimitPerMinute"] = "10",
            ["PR3_App__RateLimits__DefaultLimitPerMinute"] = "20",
            ["PR3_App__Logging__DetailedErrors"] = "false"
        });

        var options = environment.BuildOptions(args: []);

        Assert.Equal("Production", options.AppMode);
        Assert.Equal(30, options.RateLimits.ReadLimitPerMinute);
        Assert.Equal("https://example.com", options.TrustedOrigins[0]);
    }

    [Fact]
    public void CommandLineArgumentsOverrideEnvironmentVariables()
    {
        using var environment = new ConfigurationTestEnvironment();

        environment.WriteAppsettings("Training", 60);

        using var _ = EnvironmentVariableScope.Set(new Dictionary<string, string?>
        {
            ["PR3_App__AppMode"] = "Training",
            ["PR3_App__RateLimits__ReadLimitPerMinute"] = "60",
            ["PR3_App__RateLimits__CreateLimitPerMinute"] = "20",
            ["PR3_App__RateLimits__DefaultLimitPerMinute"] = "30",
            ["PR3_App__Logging__DetailedErrors"] = "true"
        });

        var options = environment.BuildOptions([
            "--mode", "Production",
            "--origin", "https://example.com",
            "--read-limit", "30",
            "--create-limit", "10",
            "--default-limit", "20",
            "--detailed-errors", "false"
        ]);

        Assert.Equal("Production", options.AppMode);
        Assert.Equal("https://example.com", options.TrustedOrigins[0]);
        Assert.Equal(30, options.RateLimits.ReadLimitPerMinute);
        Assert.False(options.Logging.DetailedErrors);
    }

    private sealed class ConfigurationTestEnvironment : IDisposable
    {
        private readonly string _directory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

        public ConfigurationTestEnvironment()
        {
            Directory.CreateDirectory(_directory);
        }

        public void WriteAppsettings(string mode, int readLimit)
        {
            File.WriteAllText(
                Path.Combine(_directory, "appsettings.json"),
                $$"""
                {
                  "App": {
                    "AppMode": "{{mode}}",
                    "TrustedOrigins": [
                      "http://localhost:5173"
                    ],
                    "RateLimits": {
                      "ReadLimitPerMinute": {{readLimit}},
                      "CreateLimitPerMinute": 10,
                      "DefaultLimitPerMinute": 20
                    },
                    "SecurityHeaders": {
                      "EnableSecurityHeaders": true,
                      "UseNoStoreCache": true
                    },
                    "Logging": {
                      "DetailedErrors": true
                    }
                  }
                }
                """);

            File.WriteAllText(
                Path.Combine(_directory, "appsettings.Development.json"),
                """
                {
                }
                """);
        }

        public AppOptions BuildOptions(string[] args)
        {
            var configuration = new ConfigurationManager();
            AppConfiguration.Configure(configuration, _directory, "Development", args);

            return AppConfiguration.GetAppOptions(configuration, args);
        }

        public void Dispose()
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}
