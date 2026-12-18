namespace AuthRbac.Api.Models.Entities;

public class RefreshToken
{
    public int Id { get; set; }

    // SHA-256 hash of the raw token; the raw value is only ever returned to the client, never stored.
    public required string TokenHash { get; set; }

    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public DateTime ExpiresAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? RevokedAtUtc { get; set; }
    public string? ReplacedByTokenHash { get; set; }

    public bool IsActive => RevokedAtUtc is null && DateTime.UtcNow < ExpiresAtUtc;
}
