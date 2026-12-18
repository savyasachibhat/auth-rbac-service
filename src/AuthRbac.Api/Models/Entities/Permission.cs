namespace AuthRbac.Api.Models.Entities;

public class Permission
{
    public int Id { get; set; }

    // e.g. "users.read", "users.write", "users.delete"
    public required string Name { get; set; }

    public ICollection<RolePermission> RolePermissions { get; set; } = [];
}
