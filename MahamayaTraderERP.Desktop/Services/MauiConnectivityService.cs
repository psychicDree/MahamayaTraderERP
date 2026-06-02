using MahamayaTraderERP.Offline.Sync;
using Microsoft.Maui.Networking;

namespace MahamayaTraderERP.Desktop.Services;

/// <summary>
/// <see cref="IConnectivityService"/> backed by the MAUI OS connectivity API so the
/// sync engine reacts to the machine going online/offline.
/// </summary>
public sealed class MauiConnectivityService : IConnectivityService
{
    private readonly IConnectivity _connectivity;

    public MauiConnectivityService(IConnectivity connectivity)
    {
        _connectivity = connectivity;
        _connectivity.ConnectivityChanged += (_, _) => ConnectivityChanged?.Invoke(IsOnline);
    }

    /// <inheritdoc />
    public bool IsOnline => _connectivity.NetworkAccess == NetworkAccess.Internet;

    /// <inheritdoc />
    public event Action<bool>? ConnectivityChanged;
}
