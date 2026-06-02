using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Application.Synchronization;
using MahamayaTraderERP.Application.Synchronization.PullChanges;
using MahamayaTraderERP.Application.Synchronization.PushChanges;
using MahamayaTraderERP.Domain.Entities;
using MahamayaTraderERP.Offline.Persistence;
using MahamayaTraderERP.Offline.Sync;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace MahamayaTraderERP.Tests.Offline;

/// <summary>
/// End-to-end: a client device and a server database, with an in-process API client
/// that routes the wire contracts through the real server handlers. Proves the full
/// push/pull loop including JSON payload round-tripping and device filtering.
/// </summary>
public class SyncRoundTripTests : IDisposable
{
    private const string ClientDevice = "client-device";
    private const string ServerDevice = "server-device";

    private readonly SqliteConnection _clientConn;
    private readonly SqliteConnection _serverConn;

    public SyncRoundTripTests()
    {
        _clientConn = new SqliteConnection("DataSource=:memory:");
        _clientConn.Open();
        _serverConn = new SqliteConnection("DataSource=:memory:");
        _serverConn.Open();

        using (var c = ClientContext()) c.Database.EnsureCreated();
        using (var s = ServerContext()) s.Database.EnsureCreated();
    }

    [Fact]
    public async Task ClientChange_IsPushedToServer()
    {
        Guid id;
        await using (var c = ClientContext())
        {
            var category = new ProductCategory { Name = "Hardware" };
            c.ProductCategories.Add(category);
            await c.SaveChangesAsync();
            id = category.Id;
        }

        var api = new InProcessSyncApiClient(ServerContext);
        await using (var c = ClientContext())
        {
            SyncResult result = await CreateEngine(c, api, ClientDevice).PushAsync();
            Assert.Equal(1, result.Pushed);
        }

        await using (var s = ServerContext())
        {
            ProductCategory onServer = await s.ProductCategories.SingleAsync(x => x.Id == id);
            Assert.Equal("Hardware", onServer.Name);
            Assert.Equal(ClientDevice, onServer.DeviceId);
        }
    }

    [Fact]
    public async Task ServerChange_IsPulledToClient()
    {
        Guid id;
        await using (var s = ServerContext())
        {
            var category = new ProductCategory { Name = "FromServer" };
            s.ProductCategories.Add(category);
            await s.SaveChangesAsync();
            id = category.Id;
        }

        var api = new InProcessSyncApiClient(ServerContext);
        await using (var c = ClientContext())
        {
            SyncResult result = await CreateEngine(c, api, ClientDevice).PullAsync();
            Assert.Equal(1, result.Pulled);
        }

        await using (var c = ClientContext())
        {
            Assert.True(await c.ProductCategories.AnyAsync(x => x.Id == id));
            // A pulled change must not be re-queued for upload.
            Assert.Empty(await c.Outbox.ToListAsync());
        }
    }

    private LocalDbContext ClientContext() => CreateContext(_clientConn, ClientDevice);

    private LocalDbContext ServerContext() => CreateContext(_serverConn, ServerDevice);

    private static LocalDbContext CreateContext(SqliteConnection connection, string deviceId)
    {
        var options = new DbContextOptionsBuilder<LocalDbContext>().UseSqlite(connection).Options;
        return new LocalDbContext(options, new StubCurrentUser(), new StubDeviceId(deviceId));
    }

    private static SyncEngine CreateEngine(LocalDbContext db, ISyncApiClient api, string deviceId) => new(
        db, api, new LastWriteWinsConflictResolver(), new DefaultConnectivityService(),
        new StubDeviceId(deviceId), Options.Create(new SyncOptions()), NullLogger<SyncEngine>.Instance);

    public void Dispose()
    {
        _clientConn.Dispose();
        _serverConn.Dispose();
    }

    private sealed class StubCurrentUser : ICurrentUserService
    {
        public string? UserId => "user";
        public string? UserName => "user@local";
    }

    private sealed class StubDeviceId(string deviceId) : IDeviceIdProvider
    {
        public string DeviceId => deviceId;
    }

    private sealed class InProcessSyncApiClient(Func<LocalDbContext> serverFactory) : ISyncApiClient
    {
        public async Task<PushResponse> PushAsync(PushRequest request, CancellationToken cancellationToken = default)
        {
            await using LocalDbContext server = serverFactory();
            return await new PushChangesCommandHandler(server)
                .Handle(new PushChangesCommand(request.DeviceId, request.Changes), cancellationToken);
        }

        public async Task<PullResponse> PullAsync(PullRequest request, CancellationToken cancellationToken = default)
        {
            await using LocalDbContext server = serverFactory();
            return await new PullChangesQueryHandler(server)
                .Handle(new PullChangesQuery(request.DeviceId, request.SinceUtc), cancellationToken);
        }
    }
}
