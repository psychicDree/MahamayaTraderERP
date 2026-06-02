using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Application.Synchronization;
using MahamayaTraderERP.Domain.Entities;
using MahamayaTraderERP.Offline.Persistence;
using MahamayaTraderERP.Offline.Sync;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace MahamayaTraderERP.Tests.Offline;

public class SyncEngineTests : OfflineTestBase
{
    private SyncEngine CreateEngine(LocalDbContext db, ISyncApiClient api) => new(
        db,
        api,
        new LastWriteWinsConflictResolver(),
        new DefaultConnectivityService(),
        new FixedDeviceIdProvider(),
        Options.Create(new SyncOptions()),
        NullLogger<SyncEngine>.Instance);

    private async Task<Guid> SeedCategoryAsync(string name)
    {
        var id = Guid.NewGuid();
        await using var db = CreateContext();
        db.ProductCategories.Add(new ProductCategory { Id = id, Name = name });
        await db.SaveChangesAsync();
        return id;
    }

    [Fact]
    public async Task Push_WhenServerAccepts_MarksOutboxSent()
    {
        Guid categoryId = await SeedCategoryAsync("Electrical");
        var api = new FakeSyncApiClient
        {
            PushResult = new PushResponse(new[] { categoryId }, Array.Empty<SyncConflict>())
        };

        await using (var db = CreateContext())
        {
            SyncResult result = await CreateEngine(db, api).PushAsync();
            Assert.Equal(1, result.Pushed);
            Assert.True(result.IsSuccess);
        }

        await using (var verify = CreateContext())
        {
            Assert.Equal(OutboxEntryState.Sent, await verify.Outbox.Select(o => o.State).SingleAsync());
        }
    }

    [Fact]
    public async Task Push_WhenServerFails_MarksFailedAndIncrementsAttempts()
    {
        await SeedCategoryAsync("Plumbing");
        var api = new FakeSyncApiClient { FailPush = true };

        await using (var db = CreateContext())
        {
            SyncResult result = await CreateEngine(db, api).PushAsync();
            Assert.Equal(1, result.Failed);
            Assert.Equal(SyncStatus.SyncFailed, result.Status);
        }

        await using (var verify = CreateContext())
        {
            OutboxEntry entry = await verify.Outbox.SingleAsync();
            Assert.Equal(OutboxEntryState.Failed, entry.State);
            Assert.Equal(1, entry.Attempts);
            Assert.NotNull(entry.LastError);
        }
    }

    [Fact]
    public async Task Pull_AppliesNewServerEntity_WithoutEchoingToOutbox()
    {
        var remoteId = Guid.NewGuid();
        var remote = new ProductCategory
        {
            Id = remoteId,
            Name = "Hardware",
            Version = 1,
            CreatedAt = DateTimeOffset.UtcNow,
            DeviceId = "server"
        };
        var envelope = new ChangeEnvelope(
            nameof(ProductCategory), remoteId, SyncOperation.Create,
            SyncJson.Serialize(remote), 1, "server", DateTimeOffset.UtcNow);

        var api = new FakeSyncApiClient
        {
            PullResult = new PullResponse(new[] { envelope }, DateTimeOffset.UtcNow)
        };

        await using (var db = CreateContext())
        {
            SyncResult result = await CreateEngine(db, api).PullAsync();
            Assert.Equal(1, result.Pulled);
        }

        await using (var verify = CreateContext())
        {
            ProductCategory applied = await verify.ProductCategories.SingleAsync(c => c.Id == remoteId);
            Assert.Equal("Hardware", applied.Name);
            Assert.Empty(await verify.Outbox.ToListAsync());
        }
    }

    private sealed class FixedDeviceIdProvider : IDeviceIdProvider
    {
        public string DeviceId => "test-device";
    }

    private sealed class FakeSyncApiClient : ISyncApiClient
    {
        public PushResponse PushResult { get; set; } = new(Array.Empty<Guid>(), Array.Empty<SyncConflict>());
        public PullResponse PullResult { get; set; } = new(Array.Empty<ChangeEnvelope>(), DateTimeOffset.UtcNow);
        public bool FailPush { get; set; }
        public bool FailPull { get; set; }

        public Task<PushResponse> PushAsync(PushRequest request, CancellationToken cancellationToken = default)
            => FailPush ? throw new HttpRequestException("push failed") : Task.FromResult(PushResult);

        public Task<PullResponse> PullAsync(PullRequest request, CancellationToken cancellationToken = default)
            => FailPull ? throw new HttpRequestException("pull failed") : Task.FromResult(PullResult);
    }
}
