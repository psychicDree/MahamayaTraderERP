using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace MahamayaTraderERP.Desktop.Services;

/// <summary>
/// Bridges <see cref="DesktopAuthService"/> to Blazor's authorization system so
/// <c>[Authorize]</c> and <c>AuthorizeView</c> reflect the desktop session, including
/// role-based checks.
/// </summary>
public sealed class DesktopAuthStateProvider : AuthenticationStateProvider
{
    private const string AuthenticationType = "jwt";

    private readonly DesktopAuthService _authService;

    public DesktopAuthStateProvider(DesktopAuthService authService)
    {
        _authService = authService;
        _authService.StateChanged += () => NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        // On first evaluation, attempt to restore a session from stored tokens.
        await _authService.EnsureInitializedAsync();

        if (!_authService.IsAuthenticated)
        {
            return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, _authService.FullName ?? _authService.Email ?? string.Empty),
            new(ClaimTypes.Email, _authService.Email ?? string.Empty)
        };
        claims.AddRange(_authService.Roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var identity = new ClaimsIdentity(claims, AuthenticationType);
        return new AuthenticationState(new ClaimsPrincipal(identity));
    }
}
