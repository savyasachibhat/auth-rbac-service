using System.ComponentModel.DataAnnotations;

namespace AuthRbac.Api.Models.Dtos;

public record UserResponse(
    int Id,
    string Email,
    string FirstName,
    string LastName,
    bool IsActive,
    IReadOnlyList<string> Roles);

public record UpdateUserRequest(
    [Required] string FirstName,
    [Required] string LastName,
    bool? IsActive,
    IReadOnlyList<string>? Roles);
