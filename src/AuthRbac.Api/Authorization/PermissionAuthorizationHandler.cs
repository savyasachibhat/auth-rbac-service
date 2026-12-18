using Microsoft.AspNetCore.Authorization;

namespace AuthRbac.Api.Authorization;

// Permissions are embedded as claims in the access token at login time, so this handler
// only ever inspects the token - it never needs to hit the database per request.
public class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        var hasPermission = context.User.Claims.Any(c =>
            c.Type == ClaimTypesExtensions.Permission && c.Value == requirement.Permission);

        if (hasPermission)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

public static class ClaimTypesExtensions
{
    public const string Permission = "permission";
}
