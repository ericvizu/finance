namespace Finance.Entities;

// Long-lived token used only to get a new access token (JWT).
// Only the SHA-256 hash is stored, so a database leak doesn't expose usable tokens.
public class RefreshToken
{
    public Guid Id { get; set; } // PK

    public Guid UserId { get; set; } // FK from User
    public User User { get; set; } = null!;

    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; }

    // Set on logout, on rotation (the token was exchanged) or when reuse is detected
    public DateTime? RevokedAt { get; set; }
    public Guid? ReplacedByTokenId { get; set; }

    public bool IsActive(DateTime now) => RevokedAt == null && ExpiresAt > now;
}
