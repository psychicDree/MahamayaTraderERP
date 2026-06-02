using MahamayaTraderERP.Application.Authentication.Models;
using MahamayaTraderERP.Domain.Common;

namespace MahamayaTraderERP.Desktop.Services;

/// <summary>
/// Talks to the server's auth endpoints. Uses a "bare" <see cref="HttpClient"/>
/// (no auth handler) so refresh calls never recurse through the token handler.
/// </summary>
public interface IAuthApiClient
{
    /// <summary>Authenticates and returns the issued tokens, or an error.</summary>
    Task<Result<AuthResult>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);

    /// <summary>Exchanges a refresh token for a new token pair, or an error.</summary>
    Task<Result<AuthResult>> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default);

    /// <summary>Revokes a refresh token (logout). Best-effort; never throws.</summary>
    Task RevokeAsync(string refreshToken, CancellationToken cancellationToken = default);
}
