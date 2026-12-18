using System.IdentityModel.Tokens.Jwt;
using AuthRbac.Api.Models.Entities;
using AuthRbac.Api.Options;
using AuthRbac.Api.Services;
using Microsoft.Extensions.Options;
using Xunit;

namespace AuthRbac.Tests.Unit;

public class TokenServiceTests
{
    private static TokenService CreateService() => new(Options.Create(new JwtOptions
    {
        Issuer = "test-issuer",
        Audience = "test-audience",
        SecretKey = "unit-test-secret-key-at-least-32-characters-long",
        AccessTokenMinutes = 15,
        RefreshTokenDays = 7,
    }));

    private static User CreateUser() => new()
    {
        Id = 1,
        Email = "a@b.com",
        PasswordHash = "irrelevant",
        FirstName = "A",
        LastName = "B",
    };

    [Fact]
    public void GenerateAccessToken_IncludesRoleAndPermissionClaims()
    {
        var token = CreateService().GenerateAccessToken(CreateUser(), ["Admin"], ["users.read", "users.write"]);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token.Value);

        Assert.Contains(jwt.Claims, c => c.Value == "Admin");
        Assert.Contains(jwt.Claims, c => c.Type == "permission" && c.Value == "users.read");
        Assert.Contains(jwt.Claims, c => c.Type == "permission" && c.Value == "users.write");
        Assert.Equal("test-issuer", jwt.Issuer);
    }

    [Fact]
    public void HashToken_IsDeterministic_AndDoesNotEqualRawToken()
    {
        var service = CreateService();
        var raw = service.GenerateRefreshToken();

        var hash1 = service.HashToken(raw);
        var hash2 = service.HashToken(raw);

        Assert.Equal(hash1, hash2);
        Assert.NotEqual(raw, hash1);
    }

    [Fact]
    public void GenerateRefreshToken_ProducesUniqueValues()
    {
        var service = CreateService();
        var tokens = Enumerable.Range(0, 10).Select(_ => service.GenerateRefreshToken()).ToList();

        Assert.Equal(tokens.Count, tokens.Distinct().Count());
    }
}
