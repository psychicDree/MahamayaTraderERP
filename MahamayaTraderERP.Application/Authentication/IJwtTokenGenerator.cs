using MahamayaTraderERP.Application.Authentication.Models;

namespace MahamayaTraderERP.Application.Authentication;

/// <summary>Generates signed JSON Web Tokens for authenticated users.</summary>
public interface IJwtTokenGenerator
{
    /// <summary>Creates a signed access token for the specified user.</summary>
    /// <param name="user">The user the token is issued for.</param>
    /// <returns>The encoded token and its expiry.</returns>
    JwtToken GenerateToken(AuthenticatedUser user);

    /// <summary>Creates a new cryptographically-random refresh token and its expiry.</summary>
    JwtToken GenerateRefreshToken();
}
