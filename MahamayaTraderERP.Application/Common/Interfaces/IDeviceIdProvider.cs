namespace MahamayaTraderERP.Application.Common.Interfaces;

/// <summary>
/// Supplies a stable identifier for the device/host on which the application is
/// running. Used to attribute changes during offline synchronization.
/// </summary>
public interface IDeviceIdProvider
{
    /// <summary>Gets the stable device identifier.</summary>
    string DeviceId { get; }
}
