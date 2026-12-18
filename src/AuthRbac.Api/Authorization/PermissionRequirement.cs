using Microsoft.AspNetCore.Authorization;

namespace AuthRbac.Api.Authorization;

public class PermissionRequirement(string permission) : IAuthorizationRequirement
{
    public string Permission { get; } = permission;
}
