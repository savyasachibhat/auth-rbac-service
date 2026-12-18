using AuthRbac.Api.Data;
using AuthRbac.Api.Models.Dtos;
using AuthRbac.Api.Models.Entities;
using AuthRbac.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AuthRbac.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(AppDbContext db, IPasswordHasher passwordHasher, ITokenService tokenService)
    : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<UserResponse>> Register(RegisterRequest request)
    {
        if (await db.Users.AnyAsync(u => u.Email == request.Email))
        {
            return Conflict(new { message = "An account with this email already exists." });
        }

        var userRole = await db.Roles.FirstOrDefaultAsync(r => r.Name == "User");
        if (userRole is null)
        {
            return Problem("Default 'User' role is not seeded yet.", statusCode: StatusCodes.Status500InternalServerError);
        }

        var user = new User
        {
            Email = request.Email,
            PasswordHash = passwordHasher.Hash(request.Password),
            FirstName = request.FirstName,
            LastName = request.LastName,
        };
        user.UserRoles.Add(new UserRole { Role = userRole });

        db.Users.Add(user);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(Register), new UserResponse(
            user.Id, user.Email, user.FirstName, user.LastName, user.IsActive, ["User"]));
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        var user = await LoadUserWithAccessAsync(u => u.Email == request.Email);

        if (user is null || !passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            return Unauthorized(new { message = "Invalid email or password." });
        }

        if (!user.IsActive)
        {
            return Unauthorized(new { message = "This account has been deactivated." });
        }

        return await IssueTokensAsync(user);
    }

    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResponse>> Refresh(RefreshRequest request)
    {
        var tokenHash = tokenService.HashToken(request.RefreshToken);
        var existingToken = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == tokenHash);

        if (existingToken is null || !existingToken.IsActive)
        {
            return Unauthorized(new { message = "Refresh token is invalid, expired, or revoked." });
        }

        var user = await LoadUserWithAccessAsync(u => u.Id == existingToken.UserId);
        if (user is null || !user.IsActive)
        {
            return Unauthorized(new { message = "This account is no longer active." });
        }

        existingToken.RevokedAtUtc = DateTime.UtcNow;

        var result = await IssueTokensAsync(user);

        existingToken.ReplacedByTokenHash = tokenService.HashToken(result.Value!.RefreshToken);
        await db.SaveChangesAsync();

        return result;
    }

    [HttpPost("revoke")]
    public async Task<IActionResult> Revoke(RevokeRequest request)
    {
        var tokenHash = tokenService.HashToken(request.RefreshToken);
        var existingToken = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == tokenHash);

        if (existingToken is null || !existingToken.IsActive)
        {
            return NotFound(new { message = "Refresh token not found or already revoked." });
        }

        existingToken.RevokedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();

        return NoContent();
    }

    private Task<User?> LoadUserWithAccessAsync(System.Linq.Expressions.Expression<Func<User, bool>> predicate) =>
        db.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role).ThenInclude(r => r.RolePermissions)
            .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(predicate);

    private async Task<ActionResult<AuthResponse>> IssueTokensAsync(User user)
    {
        var roles = user.UserRoles.Select(ur => ur.Role.Name).Distinct().ToList();
        var permissions = user.UserRoles
            .SelectMany(ur => ur.Role.RolePermissions.Select(rp => rp.Permission.Name))
            .Distinct()
            .ToList();

        var accessToken = tokenService.GenerateAccessToken(user, roles, permissions);
        var rawRefreshToken = tokenService.GenerateRefreshToken();

        db.RefreshTokens.Add(new RefreshToken
        {
            TokenHash = tokenService.HashToken(rawRefreshToken),
            UserId = user.Id,
            ExpiresAtUtc = DateTime.UtcNow.Add(tokenService.RefreshTokenLifetime),
        });
        await db.SaveChangesAsync();

        return new AuthResponse(accessToken.Value, accessToken.ExpiresAtUtc, rawRefreshToken);
    }
}
