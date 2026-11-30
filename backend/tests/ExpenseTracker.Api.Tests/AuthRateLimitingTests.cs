using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseTracker.Api.Tests;

/// <summary>Brute-force protection on the public login and registration endpoints.</summary>
public class AuthRateLimitingTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>Same API with only 3 login/register attempts per minute.</summary>
    private sealed class StrictLimitApiFactory : ApiFactory
    {
        protected override int AuthAttemptsPerWindow => 3;
    }

    [Fact]
    public async Task Login_AfterTooManyAttempts_Returns429WithRetryAfterAndErrorCode()
    {
        // A factory per test: the limiter keeps its counters for the lifetime of the app.
        await using var factory = new StrictLimitApiFactory();
        var client = factory.CreateClient();

        for (var attempt = 1; attempt <= 3; attempt++)
        {
            var allowed = await client.LoginAsync("someone@example.com", "wrong-password", Ct);
            Assert.Equal(HttpStatusCode.Unauthorized, allowed.StatusCode);
        }

        var rejected = await client.LoginAsync("someone@example.com", "wrong-password", Ct);

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.True(rejected.Headers.RetryAfter is not null, "429 responses should say when to retry.");
        var problem = await rejected.Content.ReadFromJsonAsync<ProblemDetails>(Ct);
        Assert.Equal("auth.too_many_attempts", problem?.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task Register_AfterTooManyAttempts_Returns429()
    {
        await using var factory = new StrictLimitApiFactory();
        var client = factory.CreateClient();

        for (var attempt = 1; attempt <= 3; attempt++)
        {
            await client.RegisterAsync(ApiTestHelpers.UniqueEmail(), Ct);
        }

        var rejected = await client.RegisterAsync(ApiTestHelpers.UniqueEmail(), Ct);

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
    }

    [Fact]
    public async Task LoginAndRegistration_ShareOneBudgetPerClient()
    {
        await using var factory = new StrictLimitApiFactory();
        var client = factory.CreateClient();

        await client.LoginAsync("someone@example.com", "wrong-password", Ct);
        await client.RegisterAsync(ApiTestHelpers.UniqueEmail(), Ct);
        await client.LoginAsync("someone@example.com", "wrong-password", Ct);

        var rejected = await client.RegisterAsync(ApiTestHelpers.UniqueEmail(), Ct);

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
    }

    [Fact]
    public async Task EachClientAddress_HasItsOwnBudget()
    {
        // Behind nginx the client address is the last X-Forwarded-For entry (see ForwardedHeadersExtensions).
        await using var factory = new StrictLimitApiFactory();
        var first = factory.CreateClient();
        first.DefaultRequestHeaders.Add("X-Forwarded-For", "203.0.113.10");
        var second = factory.CreateClient();
        second.DefaultRequestHeaders.Add("X-Forwarded-For", "203.0.113.20");

        for (var attempt = 1; attempt <= 3; attempt++)
        {
            await first.LoginAsync("someone@example.com", "wrong-password", Ct);
        }

        var firstRejected = await first.LoginAsync("someone@example.com", "wrong-password", Ct);
        var secondAllowed = await second.LoginAsync("someone@example.com", "wrong-password", Ct);

        Assert.Equal(HttpStatusCode.TooManyRequests, firstRejected.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, secondAllowed.StatusCode);
    }

    [Fact]
    public async Task OtherEndpoints_AreNotLimitedByTheAuthPolicy()
    {
        await using var factory = new StrictLimitApiFactory();
        var client = factory.CreateClient();

        for (var attempt = 1; attempt <= 5; attempt++)
        {
            var response = await client.GetAsync("/api/categories", Ct);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }
}
