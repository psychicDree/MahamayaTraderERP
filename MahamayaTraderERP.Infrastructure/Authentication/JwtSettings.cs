namespace MahamayaTraderERP.Infrastructure.Authentication;

/// <summary>Strongly-typed JWT options bound from the "Jwt" configuration section.</summary>
public sealed class JwtSettings
{
    /// <summary>The configuration section name these settings are bound from.</summary>
    public const string SectionName = "Jwt";

    /// <summary>Gets or sets the token issuer.</summary>
    public string Issuer { get; set; } = string.Empty;

    /// <summary>Gets or sets the intended token audience.</summary>
    public string Audience { get; set; } = string.Empty;

    /// <summary>Gets or sets the symmetric signing key. Must be kept secret.</summary>
    public string SecretKey { get; set; } = string.Empty;

    /// <summary>Gets or sets the access-token lifetime in minutes.</summary>
    public int ExpiryMinutes { get; set; } = 60;

    /// <summary>Gets or sets the refresh-token lifetime in days.</summary>
    public int RefreshTokenDays { get; set; } = 7;
}
