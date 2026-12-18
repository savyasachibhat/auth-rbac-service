using AuthRbac.Api.Authorization;
using AuthRbac.Api.Models.Entities;
using AuthRbac.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AuthRbac.Api.Data;

public static class DbSeeder
{
    public static readonly string[] RoleNames = ["Admin", "Manager", "User"];

    private static readonly Dictionary<string, string[]> RolePermissions = new()
    {
        ["Admin"] = [Permissions.UsersRead, Permissions.UsersWrite, Permissions.UsersDelete],
        ["Manager"] = [Permissions.UsersRead],
        ["User"] = [],
    };

    public static async Task SeedAsync(AppDbContext db, IPasswordHasher passwordHasher)
    {
        foreach (var roleName in RoleNames)
        {
            if (!await db.Roles.AnyAsync(r => r.Name == roleName))
            {
                db.Roles.Add(new Role { Name = roleName });
            }
        }

        foreach (var permissionName in Permissions.All)
        {
            if (!await db.Permissions.AnyAsync(p => p.Name == permissionName))
            {
                db.Permissions.Add(new Permission { Name = permissionName });
            }
        }

        await db.SaveChangesAsync();

        foreach (var (roleName, permissionNames) in RolePermissions)
        {
            var role = await db.Roles.Include(r => r.RolePermissions).FirstAsync(r => r.Name == roleName);
            foreach (var permissionName in permissionNames)
            {
                if (role.RolePermissions.Any(rp => rp.PermissionId == db.Permissions.Local.First(p => p.Name == permissionName).Id))
                {
                    continue;
                }

                var permission = await db.Permissions.FirstAsync(p => p.Name == permissionName);
                if (!role.RolePermissions.Any(rp => rp.PermissionId == permission.Id))
                {
                    role.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = permission.Id });
                }
            }
        }

        await db.SaveChangesAsync();

        const string adminEmail = "priya@authrbac.local";
        if (!await db.Users.AnyAsync(u => u.Email == adminEmail))
        {
            var adminRole = await db.Roles.FirstAsync(r => r.Name == "Admin");
            var admin = new User
            {
                Email = adminEmail,
                PasswordHash = passwordHasher.Hash("Admin@12345"),
                FirstName = "Priya",
                LastName = "Sharma",
            };
            admin.UserRoles.Add(new UserRole { Role = adminRole });
            db.Users.Add(admin);
            await db.SaveChangesAsync();
        }
    }
}
