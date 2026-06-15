using Microsoft.Extensions.Options;
using task3_frameworks.Config;

namespace task3_frameworks.Tests;

public sealed class AppOptionsValidatorTests
{
    private readonly AppOptionsValidator _validator = new();

    [Fact]
    public void RejectsEmptyTrustedOrigins()
    {
        var options = ValidOptions();
        options.TrustedOrigins = [];

        var result = _validator.Validate(AppOptions.SectionName, options);

        Assert.True(result.Failed);
    }

    [Fact]
    public void RejectsWildcardOrigin()
    {
        var options = ValidOptions();
        options.TrustedOrigins = ["*"];

        var result = _validator.Validate(AppOptions.SectionName, options);

        Assert.True(result.Failed);
    }

    [Fact]
    public void RejectsInvalidUri()
    {
        var options = ValidOptions();
        options.TrustedOrigins = ["not-a-uri"];

        var result = _validator.Validate(AppOptions.SectionName, options);

        Assert.True(result.Failed);
    }

    [Fact]
    public void RejectsInvalidAppMode()
    {
        var options = ValidOptions();
        options.AppMode = "Debug";

        var result = _validator.Validate(AppOptions.SectionName, options);

        Assert.True(result.Failed);
    }

    [Theory]
    [InlineData(0, 10, 20)]
    [InlineData(30, 0, 20)]
    [InlineData(30, 10, -1)]
    public void RejectsZeroOrNegativeLimits(int readLimit, int createLimit, int defaultLimit)
    {
        var options = ValidOptions();
        options.RateLimits.ReadLimitPerMinute = readLimit;
        options.RateLimits.CreateLimitPerMinute = createLimit;
        options.RateLimits.DefaultLimitPerMinute = defaultLimit;

        var result = _validator.Validate(AppOptions.SectionName, options);

        Assert.True(result.Failed);
    }

    [Fact]
    public void RejectsCreateLimitGreaterThanReadLimit()
    {
        var options = ValidOptions();
        options.RateLimits.ReadLimitPerMinute = 10;
        options.RateLimits.CreateLimitPerMinute = 11;

        var result = _validator.Validate(AppOptions.SectionName, options);

        Assert.True(result.Failed);
    }

    [Fact]
    public void RejectsProductionWithSoftLimits()
    {
        var options = ValidProductionOptions();
        options.RateLimits.ReadLimitPerMinute = 60;

        var result = _validator.Validate(AppOptions.SectionName, options);

        Assert.True(result.Failed);
    }

    [Fact]
    public void RejectsUnsafeProductionOrigin()
    {
        var options = ValidProductionOptions();
        options.TrustedOrigins = ["http://localhost:5173"];

        var result = _validator.Validate(AppOptions.SectionName, options);

        Assert.True(result.Failed);
    }

    [Fact]
    public void AcceptsValidProductionOptions()
    {
        var result = _validator.Validate(AppOptions.SectionName, ValidProductionOptions());

        Assert.Equal(ValidateOptionsResult.Success, result);
    }

    private static AppOptions ValidOptions()
    {
        return new AppOptions
        {
            AppMode = "Training",
            TrustedOrigins = ["http://localhost:5173"],
            RateLimits = new RateLimitOptions
            {
                ReadLimitPerMinute = 60,
                CreateLimitPerMinute = 20,
                DefaultLimitPerMinute = 30
            },
            SecurityHeaders = new SecurityHeadersOptions
            {
                EnableSecurityHeaders = true,
                UseNoStoreCache = true
            },
            Logging = new LoggingOptions
            {
                DetailedErrors = true
            }
        };
    }

    private static AppOptions ValidProductionOptions()
    {
        return new AppOptions
        {
            AppMode = "Production",
            TrustedOrigins = ["https://example.com"],
            RateLimits = new RateLimitOptions
            {
                ReadLimitPerMinute = 30,
                CreateLimitPerMinute = 10,
                DefaultLimitPerMinute = 20
            },
            SecurityHeaders = new SecurityHeadersOptions
            {
                EnableSecurityHeaders = true,
                UseNoStoreCache = true
            },
            Logging = new LoggingOptions
            {
                DetailedErrors = false
            }
        };
    }
}
