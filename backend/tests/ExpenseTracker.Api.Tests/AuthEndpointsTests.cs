using System.Net;
using System.Net.Http.Json;
using ExpenseTracker.Application.Auth;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseTracker.Api.Tests;

public class AuthEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Login_WithValidCredentials_Returns200WithTokenAndUser()
    {
        var email = ApiTestHelpers.UniqueEmail();
        await _client.RegisterAsync(email, Ct);

        var response = await _client.LoginAsync(email, ApiTestHelpers.Password, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>(Ct);
        Assert.False(string.IsNullOrWhiteSpace(login?.AccessToken));
        Assert.Equal(email, login?.User.Email);
        Assert.True(login?.ExpiresAt > DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401WithGenericError()
    {
        var email = ApiTestHelpers.UniqueEmail();
        await _client.RegisterAsync(email, Ct);

        var response = await _client.LoginAsync(email, "wrong-password", Ct);

        await AssertInvalidCredentialsAsync(response);
    }

    [Fact]
    public async Task Login_WithUnknownEmail_Returns401WithSameGenericError()
    {
        var response = await _client.LoginAsync(ApiTestHelpers.UniqueEmail(), ApiTestHelpers.Password, Ct);

        await AssertInvalidCredentialsAsync(response);
    }

    [Fact]
    public async Task Login_WithMissingFields_Returns400WithErrorsPerField()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new { email = "", password = "" }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct);
        Assert.NotNull(problem);
        Assert.Contains("email", problem.Errors.Keys);
        Assert.Contains("password", problem.Errors.Keys);
    }

    private static async Task AssertInvalidCredentialsAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(Ct);
        Assert.Equal(AuthErrors.InvalidCredentials.Code, problem?.Extensions["code"]?.ToString());
    }
}
