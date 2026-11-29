using System.Net.Http.Headers;
using System.Net.Http.Json;
using ExpenseTracker.Application.Auth;

namespace ExpenseTracker.Api.Tests;

internal static class ApiTestHelpers
{
    public const string Password = "S3cure-pass";

    public static string UniqueEmail() => $"user-{Guid.NewGuid():N}@example.com";

    public static Task<HttpResponseMessage> RegisterAsync(this HttpClient client, string email, CancellationToken cancellationToken) =>
        client.PostAsJsonAsync("/api/users", new { email, displayName = "Rodrigo", password = Password }, cancellationToken);

    public static Task<HttpResponseMessage> LoginAsync(
        this HttpClient client, string email, string password, CancellationToken cancellationToken) =>
        client.PostAsJsonAsync("/api/auth/login", new { email, password }, cancellationToken);

    /// <summary>Registers a new user, logs in and returns the login payload (token + user).</summary>
    public static async Task<LoginResponse> RegisterAndLoginAsync(this HttpClient client, CancellationToken cancellationToken)
    {
        var email = UniqueEmail();
        (await client.RegisterAsync(email, cancellationToken)).EnsureSuccessStatusCode();

        var response = await client.LoginAsync(email, Password, cancellationToken);
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<LoginResponse>(cancellationToken))!;
    }

    public static HttpRequestMessage WithBearer(this HttpRequestMessage request, string token)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }

    /// <summary>Sends a request as the user that owns <paramref name="token"/>, with an optional JSON body.</summary>
    public static async Task<HttpResponseMessage> SendAsUserAsync(
        this HttpClient client,
        HttpMethod method,
        string url,
        string token,
        CancellationToken cancellationToken,
        object? body = null)
    {
        using var request = new HttpRequestMessage(method, url)
        {
            Content = body is null ? null : JsonContent.Create(body),
        };

        return await client.SendAsync(request.WithBearer(token), cancellationToken);
    }
}
