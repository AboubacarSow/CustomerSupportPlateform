namespace CustomerSupportPlateform.Domain.Entities;

/// <summary>
/// A single issued refresh token. Only its SHA-256 hash is stored; the raw value is returned
/// to the client once and never persisted.
/// </summary>
public class RefreshToken : BaseEntity
{
    public string UserId { get; private set; } = default!;
    public string TokenHash { get; private set; } = default!;
    public DateTime ExpiresAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }
    public string? ReplacedByTokenHash { get; private set; }

    public bool IsActive => RevokedAt is null && ExpiresAt > DateTime.UtcNow;

    private RefreshToken() { }

    private RefreshToken(string userId, string tokenHash, DateTime expiresAt)
    {
        UserId = userId;
        TokenHash = tokenHash;
        ExpiresAt = expiresAt;
    }

    public static RefreshToken CreateNew(string userId, string tokenHash, DateTime expiresAt)
        => new(userId, tokenHash, expiresAt);

    public void Revoke(string? replacedByTokenHash = null)
    {
        RevokedAt = DateTime.UtcNow;
        ReplacedByTokenHash = replacedByTokenHash;
    }
}
