using Microsoft.Extensions.Options;

namespace task3_frameworks.Config;

public sealed class AppOptionsValidator : IValidateOptions<AppOptions>
{
    private const int MaxProductionReadLimit = 30;
    private const int MaxProductionCreateLimit = 10;
    private const int MaxProductionDefaultLimit = 20;

    public ValidateOptionsResult Validate(string? name, AppOptions options)
    {
        var errors = new List<string>();

        ValidateAppMode(options, errors);
        ValidateTrustedOrigins(options, errors);
        ValidateRateLimits(options, errors);

        return errors.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(errors);
    }

    private static void ValidateAppMode(AppOptions options, List<string> errors)
    {
        if (!IsTraining(options) && !IsProduction(options))
        {
            errors.Add("App:AppMode must be either Training or Production.");
        }
    }

    private static void ValidateTrustedOrigins(AppOptions options, List<string> errors)
    {
        if (options.TrustedOrigins.Length == 0)
        {
            errors.Add("App:TrustedOrigins must contain at least one trusted origin.");
            return;
        }

        foreach (var origin in options.TrustedOrigins)
        {
            if (string.IsNullOrWhiteSpace(origin))
            {
                errors.Add("App:TrustedOrigins must not contain empty values.");
                continue;
            }

            if (origin.Trim() == "*")
            {
                errors.Add("App:TrustedOrigins must not contain '*'.");
                continue;
            }

            if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri))
            {
                errors.Add($"Trusted origin '{origin}' must be an absolute URI.");
                continue;
            }

            if (uri.Scheme is not ("http" or "https"))
            {
                errors.Add($"Trusted origin '{origin}' must use http or https.");
            }

            if (IsProduction(options) && IsUnsafeProductionOrigin(uri))
            {
                errors.Add($"Trusted origin '{origin}' is not allowed in Production.");
            }
        }
    }

    private static void ValidateRateLimits(AppOptions options, List<string> errors)
    {
        var rateLimits = options.RateLimits;

        if (rateLimits.ReadLimitPerMinute <= 0)
        {
            errors.Add("App:RateLimits:ReadLimitPerMinute must be greater than 0.");
        }

        if (rateLimits.CreateLimitPerMinute <= 0)
        {
            errors.Add("App:RateLimits:CreateLimitPerMinute must be greater than 0.");
        }

        if (rateLimits.DefaultLimitPerMinute <= 0)
        {
            errors.Add("App:RateLimits:DefaultLimitPerMinute must be greater than 0.");
        }

        if (rateLimits.CreateLimitPerMinute > rateLimits.ReadLimitPerMinute)
        {
            errors.Add("App:RateLimits:CreateLimitPerMinute must be less than or equal to ReadLimitPerMinute.");
        }

        if (IsProduction(options))
        {
            if (rateLimits.ReadLimitPerMinute > MaxProductionReadLimit)
            {
                errors.Add($"Production ReadLimitPerMinute must be {MaxProductionReadLimit} or lower.");
            }

            if (rateLimits.CreateLimitPerMinute > MaxProductionCreateLimit)
            {
                errors.Add($"Production CreateLimitPerMinute must be {MaxProductionCreateLimit} or lower.");
            }

            if (rateLimits.DefaultLimitPerMinute > MaxProductionDefaultLimit)
            {
                errors.Add($"Production DefaultLimitPerMinute must be {MaxProductionDefaultLimit} or lower.");
            }
        }
    }

    private static bool IsTraining(AppOptions options)
    {
        return string.Equals(options.AppMode, "Training", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsProduction(AppOptions options)
    {
        return string.Equals(options.AppMode, "Production", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsUnsafeProductionOrigin(Uri uri)
    {
        return uri.Scheme != Uri.UriSchemeHttps
            || string.Equals(uri.Host, "localhost", StringComparison.OrdinalIgnoreCase)
            || string.Equals(uri.Host, "0.0.0.0", StringComparison.OrdinalIgnoreCase)
            || string.Equals(uri.Host, "127.0.0.1", StringComparison.OrdinalIgnoreCase);
    }
}
