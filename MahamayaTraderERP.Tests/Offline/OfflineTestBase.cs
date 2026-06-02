using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Offline.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Tests.Offline;

/// <summary>
/// Base class that hosts an in-memory SQLite database shared across the
/// <see cref="LocalDbContext"/> instances created within a single test.
/// </summary>
public abstract class OfflineTestBase : IDisposable
{
    private readonly SqliteConnection _connection;

    protected OfflineTestBase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        using LocalDbContext context = CreateContext();
        context.Database.EnsureCreated();
    }

    protected const string DeviceId = "test-device";

    protected LocalDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<LocalDbContext>()
            .UseSqlite(_connection)
            .Options;

        return new LocalDbContext(options, new TestCurrentUser(), new TestDeviceIdProvider());
    }

    public void Dispose() => _connection.Dispose();

    private sealed class TestCurrentUser : ICurrentUserService
    {
        public string? UserId => "test-user";
        public string? UserName => "test@local";
    }

    private sealed class TestDeviceIdProvider : IDeviceIdProvider
    {
        public string DeviceId => OfflineTestBase.DeviceId;
    }
}
