namespace MahamayaTraderERP.Persistence.Identity;

/// <summary>
/// A long-lived, rotating credential that lets a client obtain new access tokens
/// without re-entering credentials. Tokens are single-use: refreshing revokes the
/// presented token and issues a replacement.
/// </summary>
public class RefreshToken
{
    /// <summary>Gets or sets the unique identifier of this token record.</summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Gets or sets the owning user's identifier.</summary>
    public Guid UserId { get; set; }

    /// <summary>Gets or sets the opaque, cryptographically-random token value.</summary>
    public required string Token { get; set; }

    /// <summary>Gets or sets the UTC instant after which the token is no longer valid.</summary>
    public DateTimeOffset ExpiresAtUtc { get; set; }

    /// <summary>Gets or sets the UTC instant the token was issued.</summary>
    public DateTimeOffset CreatedAtUtc { get; set; }

    /// <summary>Gets or sets the UTC instant the token was revoked, if it has been.</summary>
    public DateTimeOffset? RevokedAtUtc { get; set; }

    /// <summary>Gets or sets the token that superseded this one during rotation, if any.</summary>
    public string? ReplacedByToken { get; set; }

    /// <summary>Gets or sets the device the token was issued to, if known.</summary>
    public string? DeviceId { get; set; }

    /// <summary>Gets or sets the owning user.</summary>
    public ApplicationUser? User { get; set; }

    /// <summary>Gets a value indicating whether the token is currently usable.</summary>
    public bool IsActive(DateTimeOffset now) => RevokedAtUtc is null && now < ExpiresAtUtc;
}
