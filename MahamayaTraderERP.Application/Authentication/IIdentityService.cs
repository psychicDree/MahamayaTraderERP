using MahamayaTraderERP.Application.Authentication.Models;
using MahamayaTraderERP.Domain.Common;

namespace MahamayaTraderERP.Application.Authentication;

/// <summary>
/// Abstraction over the underlying identity store (ASP.NET Identity). Exposes only
/// the low-level operations the application needs, keeping Identity types out of
/// the application layer.
/// </summary>
public interface IIdentityService
{
    /// <summary>Creates a new user account and assigns it the specified role.</summary>
    /// <param name="request">The registration details.</param>
    /// <param name="role">The role to assign to the new user.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The created user on success; otherwise the validation errors.</returns>
    Task<Result<AuthenticatedUser>> CreateUserAsync(
        RegisterRequest request,
        string role,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifies the supplied credentials and returns the matching user. Honors account
    /// lockout: repeated failures lock the account, and a locked account is rejected
    /// even with the correct password.
    /// </summary>
    /// <param name="request">The login credentials.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The authenticated user on success; otherwise an error.</returns>
    Task<Result<AuthenticatedUser>> ValidateCredentialsAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Persists a newly-issued refresh token for a user.</summary>
    Task StoreRefreshTokenAsync(
        Guid userId,
        string token,
        DateTimeOffset expiresAtUtc,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates an existing refresh token and atomically rotates it: the presented
    /// token is revoked and replaced by <paramref name="newToken"/>. Returns the owning
    /// user on success; fails if the token is unknown, expired, or already revoked.
    /// </summary>
    Task<Result<AuthenticatedUser>> RotateRefreshTokenAsync(
        string oldToken,
        string newToken,
        DateTimeOffset newExpiresAtUtc,
        CancellationToken cancellationToken = default);

    /// <summary>Revokes a refresh token (e.g. on logout). No-op if it is unknown.</summary>
    Task RevokeRefreshTokenAsync(string token, CancellationToken cancellationToken = default);
}
