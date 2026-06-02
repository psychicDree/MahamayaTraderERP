namespace MahamayaTraderERP.Offline.Sync;

/// <summary>Reports whether the device currently has connectivity to the server.</summary>
public interface IConnectivityService
{
    /// <summary>Gets a value indicating whether the server is currently reachable.</summary>
    bool IsOnline { get; }

    /// <summary>Raised when connectivity changes; the argument is the new online state.</summary>
    event Action<bool>? ConnectivityChanged;
}

/// <summary>
/// A default, manually-controlled connectivity service. Platform heads (e.g. MAUI)
/// replace this with one backed by the OS connectivity API. Defaults to online.
/// </summary>
public sealed class DefaultConnectivityService : IConnectivityService
{
    private bool _isOnline = true;

    /// <inheritdoc />
    public bool IsOnline => _isOnline;

    /// <inheritdoc />
    public event Action<bool>? ConnectivityChanged;

    /// <summary>Sets the current connectivity state, raising the change event when it differs.</summary>
    public void SetOnline(bool isOnline)
    {
        if (_isOnline == isOnline)
        {
            return;
        }

        _isOnline = isOnline;
        ConnectivityChanged?.Invoke(isOnline);
    }
}
