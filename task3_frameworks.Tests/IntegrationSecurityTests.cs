using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace task3_frameworks.Tests;

public sealed class IntegrationSecurityTests
{
    [Fact]
    public async Task TrustedOriginReceivesCorsHeader()
    {
        using var _ = TrainingEnvironment(origin: "http://trusted.test");
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/items");
        request.Headers.Add("Origin", "http://trusted.test");

        using var response = await client.SendAsync(request);

        Assert.Equal("http://trusted.test", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }

    [Fact]
    public async Task UntrustedOriginDoesNotReceiveCorsHeader()
    {
        using var _ = TrainingEnvironment(origin: "http://trusted.test");
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/items");
        request.Headers.Add("Origin", "http://evil.test");

        using var response = await client.SendAsync(request);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task SecurityHeadersArePresent()
    {
        using var _ = TrainingEnvironment();
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/health");

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("no-store, max-age=0", response.Headers.CacheControl?.ToString());
        Assert.True(response.Headers.Contains("Pragma"));
    }

    [Fact]
    public async Task SecurityHeadersCanBeDisabled()
    {
        using var _ = TrainingEnvironment(securityHeadersEnabled: false);
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/health");

        Assert.False(response.Headers.Contains("X-Content-Type-Options"));
        Assert.False(response.Headers.Contains("X-Frame-Options"));
    }

    [Fact]
    public async Task RateLimitReturns429AfterLimitIsExceeded()
    {
        using var _ = TrainingEnvironment(readLimit: 2, createLimit: 1, defaultLimit: 2);
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        Assert.NotEqual(HttpStatusCode.TooManyRequests, (await client.GetAsync("/api/items")).StatusCode);
        Assert.NotEqual(HttpStatusCode.TooManyRequests, (await client.GetAsync("/api/items")).StatusCode);

        using var rejected = await client.GetAsync("/api/items");

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
    }

    [Fact]
    public async Task CreatePolicyIsStricterThanReadPolicy()
    {
        using var _ = TrainingEnvironment(readLimit: 3, createLimit: 1, defaultLimit: 3);
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        using var firstCreate = await client.PostAsJsonAsync("/api/items", new { name = "Created once" });
        using var secondCreate = await client.PostAsJsonAsync("/api/items", new { name = "Created twice" });
        using var firstRead = await client.GetAsync("/api/items");
        using var secondRead = await client.GetAsync("/api/items");

        Assert.NotEqual(HttpStatusCode.TooManyRequests, firstCreate.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, secondCreate.StatusCode);
        Assert.NotEqual(HttpStatusCode.TooManyRequests, firstRead.StatusCode);
        Assert.NotEqual(HttpStatusCode.TooManyRequests, secondRead.StatusCode);
    }

    [Fact]
    public async Task TrainingReturnsDetailedError()
    {
        using var _ = TrainingEnvironment(defaultLimit: 10);
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/error-demo");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Contains("Demo exception", body);
        Assert.Contains("InvalidOperationException", body);
    }

    [Fact]
    public async Task ProductionReturnsShortError()
    {
        using var _ = ProductionEnvironment(defaultLimit: 10);
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/error-demo");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Contains("Internal server error", body);
        Assert.DoesNotContain("Demo exception", body);
        Assert.DoesNotContain("InvalidOperationException", body);
    }

    private static EnvironmentVariableScope TrainingEnvironment(
        string origin = "http://localhost:5173",
        int readLimit = 60,
        int createLimit = 20,
        int defaultLimit = 30,
        bool securityHeadersEnabled = true)
    {
        return EnvironmentVariableScope.Set(new Dictionary<string, string?>
        {
            ["PR3_App__AppMode"] = "Training",
            ["PR3_App__TrustedOrigins__0"] = origin,
            ["PR3_App__RateLimits__ReadLimitPerMinute"] = readLimit.ToString(),
            ["PR3_App__RateLimits__CreateLimitPerMinute"] = createLimit.ToString(),
            ["PR3_App__RateLimits__DefaultLimitPerMinute"] = defaultLimit.ToString(),
            ["PR3_App__SecurityHeaders__EnableSecurityHeaders"] = securityHeadersEnabled.ToString().ToLowerInvariant(),
            ["PR3_App__SecurityHeaders__UseNoStoreCache"] = "true",
            ["PR3_App__Logging__DetailedErrors"] = "true"
        });
    }

    private static EnvironmentVariableScope ProductionEnvironment(int defaultLimit = 20)
    {
        return EnvironmentVariableScope.Set(new Dictionary<string, string?>
        {
            ["PR3_App__AppMode"] = "Production",
            ["PR3_App__TrustedOrigins__0"] = "https://example.com",
            ["PR3_App__RateLimits__ReadLimitPerMinute"] = "30",
            ["PR3_App__RateLimits__CreateLimitPerMinute"] = "10",
            ["PR3_App__RateLimits__DefaultLimitPerMinute"] = defaultLimit.ToString(),
            ["PR3_App__SecurityHeaders__EnableSecurityHeaders"] = "true",
            ["PR3_App__SecurityHeaders__UseNoStoreCache"] = "true",
            ["PR3_App__Logging__DetailedErrors"] = "false"
        });
    }
}
