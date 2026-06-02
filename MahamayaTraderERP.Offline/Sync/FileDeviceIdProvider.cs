using MahamayaTraderERP.Application.Common.Interfaces;

namespace MahamayaTraderERP.Offline.Sync;

/// <summary>
/// A device-id provider that persists a generated GUID to a file so the device
/// keeps a stable identity across restarts. Suitable for desktop hosts; platform
/// heads may substitute secure storage.
/// </summary>
public sealed class FileDeviceIdProvider : IDeviceIdProvider
{
    /// <summary>Initializes a new instance reading or creating the id at <paramref name="filePath"/>.</summary>
    public FileDeviceIdProvider(string filePath)
    {
        if (File.Exists(filePath))
        {
            string existing = File.ReadAllText(filePath).Trim();
            if (Guid.TryParse(existing, out _))
            {
                DeviceId = existing;
                return;
            }
        }

        DeviceId = Guid.NewGuid().ToString();
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        File.WriteAllText(filePath, DeviceId);
    }

    /// <inheritdoc />
    public string DeviceId { get; }
}
