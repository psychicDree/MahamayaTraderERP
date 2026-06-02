using MahamayaTraderERP.Application.Common.Interfaces;

namespace MahamayaTraderERP.Desktop.Services;

/// <summary>
/// Supplies the currently signed-in user to the local store for audit stamping.
/// Holds the identity established at login; defaults to a local placeholder until
/// the user authenticates against the server API.
/// </summary>
public sealed class MauiCurrentUserService : ICurrentUserService
{
    /// <inheritdoc />
    public string? UserId { get; private set; }

    /// <inheritdoc />
    public string? UserName { get; private set; }

    /// <summary>Records the signed-in user after a successful login.</summary>
    public void SignIn(string userId, string userName)
    {
        UserId = userId;
        UserName = userName;
    }

    /// <summary>Clears the signed-in user on logout.</summary>
    public void SignOut()
    {
        UserId = null;
        UserName = null;
    }
}
