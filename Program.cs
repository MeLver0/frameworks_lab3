using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using task3_frameworks.Config;
using task3_frameworks.Middleware;

const string CorsPolicyName = "TrustedOrigins";
const string ReadRateLimitPolicy = "read";
const string CreateRateLimitPolicy = "create";
const string DefaultRateLimitPolicy = "default";

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.Sources.Clear();
AppConfiguration.Configure(
    builder.Configuration,
    builder.Environment.ContentRootPath,
    builder.Environment.EnvironmentName,
    args);

var appOptions = AppConfiguration.GetAppOptions(builder.Configuration, args);

ValidateOptionsBeforeStart(appOptions);

builder.Services.AddSingleton<IValidateOptions<AppOptions>, AppOptionsValidator>();
builder.Services.AddSingleton<IOptions<AppOptions>>(Options.Create(appOptions));

builder.Services.AddCors(options =>
{
    options.AddPolicy(CorsPolicyName, policy =>
    {
        policy
            .WithOrigins(appOptions.TrustedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        var policyName = context.HttpContext.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName
            ?? DefaultRateLimitPolicy;

        var message = IsTraining(appOptions) && appOptions.Logging.DetailedErrors
            ? $"Too many requests for rate limit policy '{policyName}'."
            : "Too many requests";

        context.HttpContext.Response.ContentType = "text/plain";
        await context.HttpContext.Response.WriteAsync(message, cancellationToken);
    };

    options.AddPolicy(ReadRateLimitPolicy, context =>
    {
        return CreateFixedWindowLimiter(
            context,
            ReadRateLimitPolicy,
            appOptions.RateLimits.ReadLimitPerMinute);
    });

    options.AddPolicy(CreateRateLimitPolicy, context =>
    {
        return CreateFixedWindowLimiter(
            context,
            CreateRateLimitPolicy,
            appOptions.RateLimits.CreateLimitPerMinute);
    });

    options.AddPolicy(DefaultRateLimitPolicy, context =>
    {
        return CreateFixedWindowLimiter(
            context,
            DefaultRateLimitPolicy,
            appOptions.RateLimits.DefaultLimitPerMinute);
    });
});

var app = builder.Build();

app.UseMiddleware<ErrorHandlingMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseCors(CorsPolicyName);
app.UseRateLimiter();

var items = new List<Item>
{
    new(1, "Configuration checklist"),
    new(2, "CORS policy"),
    new(3, "Rate limiting")
};

app.MapGet("/api/items", () => Results.Ok(items))
    .RequireRateLimiting(ReadRateLimitPolicy);

app.MapGet("/api/items/{id:int}", (int id) =>
    {
        var item = items.FirstOrDefault(item => item.Id == id);
        return item is null ? Results.NotFound() : Results.Ok(item);
    })
    .RequireRateLimiting(ReadRateLimitPolicy);

app.MapPost("/api/items", (CreateItemRequest request) =>
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return Results.BadRequest(new { error = "Name is required." });
        }

        var nextId = items.Count == 0 ? 1 : items.Max(item => item.Id) + 1;
        var item = new Item(nextId, request.Name.Trim());
        items.Add(item);

        return Results.Created($"/api/items/{item.Id}", item);
    })
    .RequireRateLimiting(CreateRateLimitPolicy);

app.MapGet("/api/mode", () => Results.Ok(new
    {
        appOptions.AppMode,
        appOptions.Logging.DetailedErrors
    }))
    .RequireRateLimiting(ReadRateLimitPolicy);

app.MapGet("/api/error-demo", () =>
    {
        throw new InvalidOperationException("Demo exception for error handling checks.");
    })
    .RequireRateLimiting(DefaultRateLimitPolicy);

app.MapGet("/health", () => Results.Ok(new { status = "ok" }))
    .RequireRateLimiting(ReadRateLimitPolicy);

app.Run();

static void ValidateOptionsBeforeStart(AppOptions appOptions)
{
    var validation = new AppOptionsValidator().Validate(AppOptions.SectionName, appOptions);

    if (validation.Failed)
    {
        throw new OptionsValidationException(
            AppOptions.SectionName,
            typeof(AppOptions),
            validation.Failures);
    }
}

static bool IsTraining(AppOptions options)
{
    return string.Equals(options.AppMode, "Training", StringComparison.OrdinalIgnoreCase);
}

static RateLimitPartition<string> CreateFixedWindowLimiter(
    HttpContext context,
    string policyName,
    int permitLimit)
{
    var key = $"{policyName}:{context.Connection.RemoteIpAddress?.ToString() ?? "unknown"}";

    return RateLimitPartition.GetFixedWindowLimiter(
        key,
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            QueueLimit = 0,
            Window = TimeSpan.FromMinutes(1),
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            AutoReplenishment = true
        });
}

public sealed record Item(int Id, string Name);

public sealed record CreateItemRequest(string Name);

public partial class Program;
