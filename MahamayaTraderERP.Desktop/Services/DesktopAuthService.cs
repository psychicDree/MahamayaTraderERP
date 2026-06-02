using MahamayaTraderERP.Application.Authentication.Models;
using MahamayaTraderERP.Domain.Common;

namespace MahamayaTraderERP.Desktop.Services;

/// <summary>
/// The desktop's authentication session. Performs login/logout, restores a session
/// from stored tokens on startup, and refreshes the access token transparently
/// (de-duplicating concurrent refreshes so the single-use refresh token is not
/// spent twice).
/// </summary>
public sealed class DesktopAuthService
{
    private readonly ITokenStore _tokenStore;
    private readonly IAuthApiClient _api;
    private readonly MauiCurrentUserService _currentUser;

    private readonly SemaphoreSlim _initGate = new(1, 1);
    private readonly SemaphoreSlim _refreshGate = new(1, 1);
    private bool _initialized;

    public DesktopAuthService(ITokenStore tokenStore, IAuthApiClient api, MauiCurrentUserService currentUser)
    {
        _tokenStore = tokenStore;
        _api = api;
        _currentUser = currentUser;
    }

    /// <summary>Raised whenever the authenticated state changes.</summary>
    public event Action? StateChanged;

    /// <summary>Gets a value indicating whether a user is currently signed in.</summary>
    public bool IsAuthenticated { get; private set; }

    /// <summary>Gets the signed-in user's email, if any.</summary>
    public string? Email { get; private set; }

    /// <summary>Gets the signed-in user's display name, if any.</summary>
    public string? FullName { get; private set; }

    /// <summary>Gets the signed-in user's roles.</summary>
    public IReadOnlyList<string> Roles { get; private set; } = Array.Empty<string>();

    /// <summary>Restores a session from stored tokens the first time it is called.</summary>
    public async Task EnsureInitializedAsync()
    {
        if (_initialized)
        {
            return;
        }

        await _initGate.WaitAsync();
        try
        {
            if (_initialized)
            {
                return;
            }

            string? refresh = await _tokenStore.GetRefreshTokenAsync();
            if (!string.IsNullOrEmpty(refresh))
            {
                Result<AuthResult> result = await _api.RefreshAsync(refresh);
                if (result.IsSuccess)
                {
                    await PersistAndApplyAsync(result.Value);
                }
                else
                {
                    await _tokenStore.ClearAsync();
                }
            }

            _initialized = true;
        }
        finally
        {
            _initGate.Release();
        }
    }

    /// <summary>Authenticates with the server and starts a session.</summary>
    public async Task<Result> LoginAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        Result<AuthResult> result =
            await _api.LoginAsync(new LoginRequest(email, password), cancellationToken);

        if (result.IsFailure)
        {
            return Result.Failure(result.Errors);
        }

        await PersistAndApplyAsync(result.Value);
        _initialized = true;
        return Result.Success();
    }

    /// <summary>Revokes the session server-side and clears local state.</summary>
    public async Task LogoutAsync()
    {
        string? refresh = await _tokenStore.GetRefreshTokenAsync();
        if (!string.IsNullOrEmpty(refresh))
        {
            await _api.RevokeAsync(refresh);
        }

        await _tokenStore.ClearAsync();
        ClearSession();
    }

    /// <summary>
    /// Refreshes the access token. <paramref name="staleAccessToken"/> is the token the
    /// caller observed a 401 with; if a concurrent caller already refreshed, this returns
    /// success without spending the refresh token again.
    /// </summary>
    public async Task<bool> TryRefreshAsync(string? staleAccessToken, CancellationToken cancellationToken = default)
    {
        await _refreshGate.WaitAsync(cancellationToken);
        try
        {
            string? current = await _tokenStore.GetAccessTokenAsync();
            if (!string.Equals(current, staleAccessToken, StringComparison.Ordinal))
            {
                return true; // Another caller already refreshed.
            }

            string? refresh = await _tokenStore.GetRefreshTokenAsync();
            if (string.IsNullOrEmpty(refresh))
            {
                return false;
            }

            Result<AuthResult> result = await _api.RefreshAsync(refresh, cancellationToken);
            if (result.IsFailure)
            {
                await _tokenStore.ClearAsync();
                ClearSession();
                return false;
            }

            await PersistAndApplyAsync(result.Value);
            return true;
        }
        finally
        {
            _refreshGate.Release();
        }
    }

    private async Task PersistAndApplyAsync(AuthResult result)
    {
        await _tokenStore.SaveAsync(result.AccessToken, result.RefreshToken);

        Email = result.Email;
        FullName = result.FullName;
        Roles = result.Roles;
        IsAuthenticated = true;

        string userId = JwtClaims.Read(result.AccessToken, "sub") ?? result.Email;
        _currentUser.SignIn(userId, result.FullName);

        StateChanged?.Invoke();
    }

    private void ClearSession()
    {
        Email = null;
        FullName = null;
        Roles = Array.Empty<string>();
        IsAuthenticated = false;
        _currentUser.SignOut();
        StateChanged?.Invoke();
    }
}
