using System.Net;
using System.Net.Http.Json;
using AuthRbac.Api.Models.Dtos;
using Xunit;

namespace AuthRbac.Tests.Integration;

public class AuthEndpointsTests : IAsyncLifetime
{
    private CustomWebApplicationFactory _factory = null!;
    private HttpClient _client = null!;

    public Task InitializeAsync()
    {
        _factory = new CustomWebApplicationFactory();
        _client = _factory.CreateClient();
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
    }

    [Fact]
    public async Task Register_WithNewEmail_Returns201()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("new@test.com", "Password123", "New", "User"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Register_WithDuplicateEmail_Returns409()
    {
        var request = new RegisterRequest("dup@test.com", "Password123", "Dup", "User");
        await _client.PostAsJsonAsync("/api/auth/register", request);

        var response = await _client.PostAsJsonAsync("/api/auth/register", request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401()
    {
        await _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("wrongpw@test.com", "Password123", "A", "B"));

        var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("wrongpw@test.com", "WrongPassword"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsTokens()
    {
        await _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("ok@test.com", "Password123", "A", "B"));

        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest("ok@test.com", "Password123"));
        var body = await response.Content.ReadFromJsonAsync<AuthResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(body!.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(body.RefreshToken));
    }

    [Fact]
    public async Task Refresh_WithAlreadyRotatedToken_Returns401()
    {
        await _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("refresh@test.com", "Password123", "A", "B"));
        var loginResponse = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("refresh@test.com", "Password123"));
        var tokens = await loginResponse.Content.ReadFromJsonAsync<AuthResponse>();

        // The first refresh rotates and revokes the original token.
        await _client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(tokens!.RefreshToken));

        // Reusing the now-revoked token must fail.
        var reuseResponse = await _client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(tokens.RefreshToken));

        Assert.Equal(HttpStatusCode.Unauthorized, reuseResponse.StatusCode);
    }
}
