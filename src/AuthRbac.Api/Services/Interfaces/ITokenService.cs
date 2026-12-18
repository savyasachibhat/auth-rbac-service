using AuthRbac.Api.Models.Entities;

namespace AuthRbac.Api.Services.Interfaces;

public record AccessToken(string Value, DateTime ExpiresAtUtc);

public interface ITokenService
{
    AccessToken GenerateAccessToken(User user, IReadOnlyList<string> roles, IReadOnlyList<string> permissions);

    string GenerateRefreshToken();

    string HashToken(string rawToken);

    TimeSpan RefreshTokenLifetime { get; }
}
