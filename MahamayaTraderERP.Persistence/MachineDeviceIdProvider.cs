using MahamayaTraderERP.Application.Common.Interfaces;

namespace MahamayaTraderERP.Persistence;

/// <summary>
/// Default <see cref="IDeviceIdProvider"/> for server-hosted contexts. Uses the
/// machine name so that server-originated changes are attributable during sync.
/// </summary>
public sealed class MachineDeviceIdProvider : IDeviceIdProvider
{
    /// <inheritdoc />
    public string DeviceId { get; } = $"server:{Environment.MachineName}";
}
