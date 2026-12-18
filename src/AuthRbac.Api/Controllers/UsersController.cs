using System.Security.Claims;
using AuthRbac.Api.Authorization;
using AuthRbac.Api.Data;
using AuthRbac.Api.Models.Dtos;
using AuthRbac.Api.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AuthRbac.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public class UsersController(AppDbContext db) : ControllerBase
{
    // Any authenticated user can see their own profile.
    [HttpGet("me")]
    public async Task<ActionResult<UserResponse>> GetMe()
    {
        var user = await LoadUserAsync(CurrentUserId);
        return user is null ? NotFound() : ToResponse(user);
    }

    // Role-based: only Admin or Manager can list all users.
    [HttpGet]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<ActionResult<IReadOnlyList<UserResponse>>> GetAll()
    {
        var users = await db.Users.Include(u => u.UserRoles).ThenInclude(ur => ur.Role).ToListAsync();
        return users.Select(ToResponse).ToList();
    }

    // Resource-level: a user can view their own record; viewing someone else's requires the users.read permission.
    [HttpGet("{id:int}")]
    public async Task<ActionResult<UserResponse>> GetById(int id)
    {
        if (id != CurrentUserId && !HasPermission(Permissions.UsersRead))
        {
            return Forbid();
        }

        var user = await LoadUserAsync(id);
        return user is null ? NotFound() : ToResponse(user);
    }

    // Resource-level: a user can edit their own name; changing IsActive/Roles requires the users.write permission.
    [HttpPut("{id:int}")]
    public async Task<ActionResult<UserResponse>> Update(int id, UpdateUserRequest request)
    {
        var isSelf = id == CurrentUserId;
        var canManage = HasPermission(Permissions.UsersWrite);

        if (!isSelf && !canManage)
        {
            return Forbid();
        }

        if ((request.IsActive is not null || request.Roles is not null) && !canManage)
        {
            return Forbid();
        }

        var user = await LoadUserAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        user.FirstName = request.FirstName;
        user.LastName = request.LastName;

        if (request.IsActive is not null)
        {
            user.IsActive = request.IsActive.Value;
        }

        if (request.Roles is not null)
        {
            var roles = await db.Roles.Where(r => request.Roles.Contains(r.Name)).ToListAsync();
            user.UserRoles.Clear();
            foreach (var role in roles)
            {
                user.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = role.Id });
            }
        }

        await db.SaveChangesAsync();
        return ToResponse(user);
    }

    // Policy-based: requires the users.delete permission, regardless of role name.
    [HttpDelete("{id:int}")]
    [Authorize(Policy = Policies.CanDeleteUsers)]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await db.Users.FindAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        db.Users.Remove(user);
        await db.SaveChangesAsync();
        return NoContent();
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? User.FindFirstValue("sub")
        ?? throw new InvalidOperationException("Token is missing a subject claim."));

    private bool HasPermission(string permission) =>
        User.Claims.Any(c => c.Type == ClaimTypesExtensions.Permission && c.Value == permission);

    private Task<User?> LoadUserAsync(int id) =>
        db.Users.Include(u => u.UserRoles).ThenInclude(ur => ur.Role).FirstOrDefaultAsync(u => u.Id == id);

    private static UserResponse ToResponse(User user) => new(
        user.Id,
        user.Email,
        user.FirstName,
        user.LastName,
        user.IsActive,
        user.UserRoles.Select(ur => ur.Role.Name).ToList());
}
