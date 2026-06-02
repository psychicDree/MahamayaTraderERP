using MahamayaTraderERP.Application.Authentication.Models;
using MahamayaTraderERP.Domain.Common;

namespace MahamayaTraderERP.Application.Authentication;

/// <summary>Coordinates user registration and login, returning issued access tokens.</summary>
public interface IAuthenticationService
{
    /// <summary>Registers a new user and issues an access token.</summary>
    /// <param name="request">The registration details.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    Task<Result<AuthResult>> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Authenticates a user and issues access and refresh tokens.</summary>
    /// <param name="request">The login credentials.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    Task<Result<AuthResult>> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Exchanges a valid refresh token for a new access/refresh token pair.</summary>
    /// <param name="refreshToken">The refresh token previously issued.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    Task<Result<AuthResult>> RefreshAsync(
        string refreshToken,
        CancellationToken cancellationToken = default);

    /// <summary>Revokes a refresh token, ending its session (logout).</summary>
    /// <param name="refreshToken">The refresh token to revoke.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    Task<Result> RevokeAsync(
        string refreshToken,
        CancellationToken cancellationToken = default);
}
