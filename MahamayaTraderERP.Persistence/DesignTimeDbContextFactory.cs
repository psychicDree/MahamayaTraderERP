using MahamayaTraderERP.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MahamayaTraderERP.Persistence;

/// <summary>
/// Enables the EF Core command-line tools (migrations) to construct an
/// <see cref="ApplicationDbContext"/> at design time without the application host.
/// The connection string is read from the <c>ConnectionStrings__DefaultConnection</c>
/// environment variable, falling back to a local development default.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    /// <inheritdoc />
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        string connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Host=localhost;Port=5432;Database=mahamaya_erp;Username=postgres;Password=postgres";

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new ApplicationDbContext(
            options,
            new DesignTimeCurrentUserService(),
            new DesignTimeDeviceIdProvider());
    }

    /// <summary>A no-op current-user service used only at design time.</summary>
    private sealed class DesignTimeCurrentUserService : ICurrentUserService
    {
        public string? UserId => null;
        public string? UserName => null;
    }

    /// <summary>A fixed device-id provider used only at design time.</summary>
    private sealed class DesignTimeDeviceIdProvider : IDeviceIdProvider
    {
        public string DeviceId => "design-time";
    }
}
