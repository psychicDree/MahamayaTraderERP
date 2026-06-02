namespace MahamayaTraderERP.Application.Authentication.Models;

/// <summary>Carries a refresh token for refresh or revoke operations.</summary>
/// <param name="RefreshToken">The refresh token previously issued to the client.</param>
public sealed record RefreshTokenRequest(string RefreshToken);
