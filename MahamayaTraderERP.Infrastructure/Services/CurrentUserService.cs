using System.Security.Claims;
using MahamayaTraderERP.Application.Common.Interfaces;
using Microsoft.AspNetCore.Http;

namespace MahamayaTraderERP.Infrastructure.Services;

/// <summary>
/// Resolves the current user from the authenticated principal on the active HTTP
/// request. Returns <c>null</c> values when there is no authenticated user
/// (for example, during background work or seeding).
/// </summary>
public sealed class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    /// <summary>Initializes a new instance of the <see cref="CurrentUserService"/> class.</summary>
    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;

    /// <inheritdoc />
    public string? UserId => User?.FindFirstValue(ClaimTypes.NameIdentifier);

    /// <inheritdoc />
    public string? UserName => User?.FindFirstValue(ClaimTypes.Email) ?? User?.Identity?.Name;
}
