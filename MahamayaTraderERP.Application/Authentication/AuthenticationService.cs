using MahamayaTraderERP.Application.Authentication.Models;
using MahamayaTraderERP.Domain.Common;

namespace MahamayaTraderERP.Application.Authentication;

/// <summary>
/// Default <see cref="IAuthenticationService"/> implementation. Orchestrates the
/// identity store and the token generator; contains no infrastructure detail.
/// </summary>
public sealed class AuthenticationService : IAuthenticationService
{
    /// <summary>
    /// The default role assigned to self-registered users. Higher-privilege roles
    /// (e.g. <see cref="Roles.Owner"/>) are granted by an administrator, never via
    /// public registration.
    /// </summary>
    public const string DefaultRole = Roles.Sales;

    private readonly IIdentityService _identityService;
    private readonly IJwtTokenGenerator _tokenGenerator;

    /// <summary>Initializes a new instance of the <see cref="AuthenticationService"/> class.</summary>
    public AuthenticationService(IIdentityService identityService, IJwtTokenGenerator tokenGenerator)
    {
        _identityService = identityService;
        _tokenGenerator = tokenGenerator;
    }

    /// <inheritdoc />
    public async Task<Result<AuthResult>> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<AuthenticatedUser> created =
            await _identityService.CreateUserAsync(request, DefaultRole, cancellationToken);

        return created.IsSuccess
            ? Result<AuthResult>.Success(await IssueTokensAsync(created.Value, cancellationToken))
            : Result<AuthResult>.Failure(created.Errors);
    }

    /// <inheritdoc />
    public async Task<Result<AuthResult>> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<AuthenticatedUser> user =
            await _identityService.ValidateCredentialsAsync(request, cancellationToken);

        return user.IsSuccess
            ? Result<AuthResult>.Success(await IssueTokensAsync(user.Value, cancellationToken))
            : Result<AuthResult>.Failure(user.Errors);
    }

    /// <inheritdoc />
    public async Task<Result<AuthResult>> RefreshAsync(
        string refreshToken,
        CancellationToken cancellationToken = default)
    {
        JwtToken newRefresh = _tokenGenerator.GenerateRefreshToken();

        Result<AuthenticatedUser> rotated = await _identityService.RotateRefreshTokenAsync(
            refreshToken, newRefresh.Value, newRefresh.ExpiresAtUtc, cancellationToken);

        if (rotated.IsFailure)
        {
            return Result<AuthResult>.Failure(rotated.Errors);
        }

        AuthenticatedUser user = rotated.Value;
        JwtToken access = _tokenGenerator.GenerateToken(user);

        return Result<AuthResult>.Success(new AuthResult(
            access.Value, access.ExpiresAtUtc,
            newRefresh.Value, newRefresh.ExpiresAtUtc,
            user.Email, user.FullName, user.Roles));
    }

    /// <inheritdoc />
    public async Task<Result> RevokeAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        await _identityService.RevokeRefreshTokenAsync(refreshToken, cancellationToken);
        return Result.Success();
    }

    private async Task<AuthResult> IssueTokensAsync(AuthenticatedUser user, CancellationToken cancellationToken)
    {
        JwtToken access = _tokenGenerator.GenerateToken(user);
        JwtToken refresh = _tokenGenerator.GenerateRefreshToken();

        await _identityService.StoreRefreshTokenAsync(
            user.Id, refresh.Value, refresh.ExpiresAtUtc, cancellationToken);

        return new AuthResult(
            access.Value, access.ExpiresAtUtc,
            refresh.Value, refresh.ExpiresAtUtc,
            user.Email, user.FullName, user.Roles);
    }
}
