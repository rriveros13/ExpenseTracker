using System.Net;
using System.Net.Http.Json;
using ExpenseTracker.Application.Abstractions;
using ExpenseTracker.Application.Users;
using ExpenseTracker.Domain.Users;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace ExpenseTracker.Api.Tests;

public class UsersEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Register_WithValidData_Returns201WithUserAndLocation()
    {
        var email = ApiTestHelpers.UniqueEmail();

        var response = await _client.RegisterAsync(email, Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.EndsWith("/api/users/me", response.Headers.Location?.ToString());
        var user = await response.Content.ReadFromJsonAsync<UserResponse>(Ct);
        Assert.Equal(email, user?.Email);
        Assert.Equal("Rodrigo", user?.DisplayName);
    }

    [Fact]
    public async Task Register_ResponseNeverExposesThePasswordOrItsHash()
    {
        var response = await _client.RegisterAsync(ApiTestHelpers.UniqueEmail(), Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(Ct);
        Assert.DoesNotContain("password", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(ApiTestHelpers.Password, body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Register_WithInvalidData_Returns400WithErrorsPerField()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/users", new { email = "not-an-email", displayName = "", password = "short" }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct);
        Assert.NotNull(problem);
        Assert.Contains("email", problem.Errors.Keys);
        Assert.Contains("displayName", problem.Errors.Keys);
        Assert.Contains("password", problem.Errors.Keys);
    }

    [Fact]
    public async Task Register_WithEmailAlreadyInUse_Returns409WithErrorCode()
    {
        var email = ApiTestHelpers.UniqueEmail();
        await _client.RegisterAsync(email, Ct);

        var response = await _client.RegisterAsync(email.ToUpperInvariant(), Ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(Ct);
        Assert.Equal(UserErrors.EmailAlreadyInUse.Code, problem?.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task GetMe_WithoutToken_Returns401()
    {
        var response = await _client.GetAsync("/api/users/me", Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetMe_WithInvalidToken_Returns401()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/users/me").WithBearer("not-a-real-token");

        var response = await _client.SendAsync(request, Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetMe_WithValidToken_ReturnsCurrentUser()
    {
        var login = await _client.RegisterAndLoginAsync(Ct);
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/users/me").WithBearer(login.AccessToken);

        var response = await _client.SendAsync(request, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var user = await response.Content.ReadFromJsonAsync<UserResponse>(Ct);
        Assert.Equal(login.User.Id, user?.Id);
    }

    [Fact]
    public async Task GetMe_WithValidTokenForUserThatNoLongerExists_Returns404()
    {
        // A correctly signed token whose user is not in storage (e.g. the account was removed).
        var ghost = User.Create(ApiTestHelpers.UniqueEmail(), "Ghost", ApiTestHelpers.Password, p => p, DateTimeOffset.UtcNow).Value;
        var token = factory.Services.GetRequiredService<ITokenGenerator>().Generate(ghost);
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/users/me").WithBearer(token.Value);

        var response = await _client.SendAsync(request, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
