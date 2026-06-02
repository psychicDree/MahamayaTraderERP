namespace MahamayaTraderERP.Application.Authentication.Models;

/// <summary>The response returned to a client after a successful registration, login, or refresh.</summary>
/// <param name="AccessToken">The bearer token to send on subsequent requests.</param>
/// <param name="AccessTokenExpiresAtUtc">When the access token expires.</param>
/// <param name="RefreshToken">The token used to obtain a new access token without re-authenticating.</param>
/// <param name="RefreshTokenExpiresAtUtc">When the refresh token expires.</param>
/// <param name="Email">The authenticated user's email address.</param>
/// <param name="FullName">The authenticated user's display name.</param>
/// <param name="Roles">The roles assigned to the authenticated user.</param>
public sealed record AuthResult(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTime RefreshTokenExpiresAtUtc,
    string Email,
    string FullName,
    IReadOnlyList<string> Roles);
