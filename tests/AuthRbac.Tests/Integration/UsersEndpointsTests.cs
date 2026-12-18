using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using AuthRbac.Api.Models.Dtos;
using Xunit;

namespace AuthRbac.Tests.Integration;

public class UsersEndpointsTests : IAsyncLifetime
{
    private const string AdminEmail = "priya@authrbac.local";
    private const string AdminPassword = "Admin@12345";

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

    private async Task<string> LoginAsync(string email, string password)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));
        var body = await response.Content.ReadFromJsonAsync<AuthResponse>();
        return body!.AccessToken;
    }

    private async Task<(int Id, string Token)> RegisterAndLoginAsync(string email)
    {
        var registerResponse = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest(email, "Password123", "Test", "User"));
        var user = await registerResponse.Content.ReadFromJsonAsync<UserResponse>();
        var token = await LoginAsync(email, "Password123");
        return (user!.Id, token);
    }

    private void AuthorizeAs(string token) =>
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

    [Fact]
    public async Task GetMe_WithoutToken_Returns401()
    {
        var response = await _client.GetAsync("/api/users/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetAll_AsRegularUser_Returns403()
    {
        var (_, token) = await RegisterAndLoginAsync("plainuser@test.com");
        AuthorizeAs(token);

        var response = await _client.GetAsync("/api/users");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetAll_AsAdmin_Returns200()
    {
        AuthorizeAs(await LoginAsync(AdminEmail, AdminPassword));

        var response = await _client.GetAsync("/api/users");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetById_AsSelf_Returns200()
    {
        var (id, token) = await RegisterAndLoginAsync("self@test.com");
        AuthorizeAs(token);

        var response = await _client.GetAsync($"/api/users/{id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetById_AsOtherUserWithoutPermission_Returns403()
    {
        var (otherId, _) = await RegisterAndLoginAsync("other@test.com");
        var (_, requesterToken) = await RegisterAndLoginAsync("requester@test.com");
        AuthorizeAs(requesterToken);

        var response = await _client.GetAsync($"/api/users/{otherId}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Delete_AsRegularUser_Returns403()
    {
        var (targetId, _) = await RegisterAndLoginAsync("target@test.com");
        var (_, deleterToken) = await RegisterAndLoginAsync("deleter@test.com");
        AuthorizeAs(deleterToken);

        var response = await _client.DeleteAsync($"/api/users/{targetId}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Delete_AsAdmin_Returns204()
    {
        var (targetId, _) = await RegisterAndLoginAsync("todelete@test.com");
        AuthorizeAs(await LoginAsync(AdminEmail, AdminPassword));

        var response = await _client.DeleteAsync($"/api/users/{targetId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }
}
