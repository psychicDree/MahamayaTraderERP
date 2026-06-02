namespace MahamayaTraderERP.Desktop.Services;

/// <summary>
/// <see cref="ITokenStore"/> backed by MAUI <see cref="SecureStorage"/> (DPAPI-backed
/// on Windows), so tokens survive restarts without being stored in plaintext.
/// </summary>
public sealed class SecureTokenStore : ITokenStore
{
    private const string AccessKey = "mahamaya.access_token";
    private const string RefreshKey = "mahamaya.refresh_token";

    public Task<string?> GetAccessTokenAsync() => SecureStorage.Default.GetAsync(AccessKey);

    public Task<string?> GetRefreshTokenAsync() => SecureStorage.Default.GetAsync(RefreshKey);

    public async Task SaveAsync(string accessToken, string refreshToken)
    {
        await SecureStorage.Default.SetAsync(AccessKey, accessToken);
        await SecureStorage.Default.SetAsync(RefreshKey, refreshToken);
    }

    public Task ClearAsync()
    {
        SecureStorage.Default.Remove(AccessKey);
        SecureStorage.Default.Remove(RefreshKey);
        return Task.CompletedTask;
    }
}
