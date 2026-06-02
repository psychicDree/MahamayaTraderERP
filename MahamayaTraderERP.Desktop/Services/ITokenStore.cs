namespace MahamayaTraderERP.Desktop.Services;

/// <summary>Persists the access and refresh tokens between requests and app restarts.</summary>
public interface ITokenStore
{
    /// <summary>Gets the current access token, or <c>null</c> if none is stored.</summary>
    Task<string?> GetAccessTokenAsync();

    /// <summary>Gets the current refresh token, or <c>null</c> if none is stored.</summary>
    Task<string?> GetRefreshTokenAsync();

    /// <summary>Stores a freshly-issued token pair.</summary>
    Task SaveAsync(string accessToken, string refreshToken);

    /// <summary>Clears all stored tokens (on logout or failed refresh).</summary>
    Task ClearAsync();
}
