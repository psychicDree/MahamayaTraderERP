namespace MahamayaTraderERP.Application.Authentication.Models;

/// <summary>An issued JSON Web Token together with its expiry.</summary>
/// <param name="Value">The encoded JWT string.</param>
/// <param name="ExpiresAtUtc">The UTC instant at which the token expires.</param>
public sealed record JwtToken(string Value, DateTime ExpiresAtUtc);
