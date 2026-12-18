namespace AuthRbac.Api.Authorization;

public static class Permissions
{
    public const string UsersRead = "users.read";
    public const string UsersWrite = "users.write";
    public const string UsersDelete = "users.delete";

    public static readonly string[] All = [UsersRead, UsersWrite, UsersDelete];
}
