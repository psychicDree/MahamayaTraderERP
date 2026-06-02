using MahamayaTraderERP.Application.Synchronization;
using MahamayaTraderERP.Application.Synchronization.PullChanges;
using MahamayaTraderERP.Application.Synchronization.PushChanges;
using MahamayaTraderERP.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Tests.Offline;

/// <summary>
/// Exercises the server-side sync handlers. They depend only on
/// <c>IApplicationDbContext</c>, which the SQLite <c>LocalDbContext</c> implements,
/// so the provider-agnostic logic is verified in-memory.
/// </summary>
public class SyncServerHandlerTests : OfflineTestBase
{
    private static ChangeEnvelope EnvelopeFor(ProductCategory category, DateTimeOffset modifiedAt) =>
        new(nameof(ProductCategory), category.Id, SyncOperation.Update,
            SyncJson.Serialize(category), category.Version, category.DeviceId ?? "remote", modifiedAt);

    [Fact]
    public async Task Push_NewEntity_IsInsertedAndAccepted()
    {
        var id = Guid.NewGuid();
        var incoming = new ProductCategory
        {
            Id = id, Name = "Imported", Version = 1, CreatedAt = DateTimeOffset.UtcNow, DeviceId = "remote"
        };
        var command = new PushChangesCommand("remote",
            new[] { EnvelopeFor(incoming, DateTimeOffset.UtcNow) });

        await using (var db = CreateContext())
        {
            PushResponse response = await new PushChangesCommandHandler(db).Handle(command, default);
            Assert.Equal(id, Assert.Single(response.AcceptedEntityIds));
            Assert.Empty(response.Conflicts);
        }

        await using (var verify = CreateContext())
        {
            Assert.True(await verify.ProductCategories.AnyAsync(c => c.Id == id));
            // Applying a pushed change server-side must not create an outbox entry.
            Assert.Empty(await verify.Outbox.ToListAsync());
        }
    }

    [Fact]
    public async Task Push_OlderThanServer_IsReportedAsConflict_AndNotApplied()
    {
        var id = Guid.NewGuid();
        await using (var seed = CreateContext())
        {
            seed.ProductCategories.Add(new ProductCategory { Id = id, Name = "ServerValue" });
            await seed.SaveChangesAsync();
        }

        var stale = new ProductCategory { Id = id, Name = "StaleClientValue", Version = 1 };
        var command = new PushChangesCommand("remote",
            new[] { EnvelopeFor(stale, DateTimeOffset.UtcNow.AddDays(-1)) });

        await using (var db = CreateContext())
        {
            PushResponse response = await new PushChangesCommandHandler(db).Handle(command, default);
            Assert.Empty(response.AcceptedEntityIds);
            Assert.Equal(id, Assert.Single(response.Conflicts).EntityId);
        }

        await using (var verify = CreateContext())
        {
            Assert.Equal("ServerValue", (await verify.ProductCategories.SingleAsync(c => c.Id == id)).Name);
        }
    }

    [Fact]
    public async Task Pull_ExcludesCallersOwnChanges_AndReturnsOthers()
    {
        await using (var seed = CreateContext())
        {
            seed.ProductCategories.Add(new ProductCategory { Name = "A" });
            seed.ProductCategories.Add(new ProductCategory { Name = "B" });
            await seed.SaveChangesAsync(); // stamped with DeviceId = OfflineTestBase.DeviceId
        }

        await using var db = CreateContext();

        PullResponse forOther = await new PullChangesQueryHandler(db)
            .Handle(new PullChangesQuery("other-device", null), default);
        Assert.Equal(2, forOther.Changes.Count);

        PullResponse forSelf = await new PullChangesQueryHandler(db)
            .Handle(new PullChangesQuery(DeviceId, null), default);
        Assert.Empty(forSelf.Changes);
    }

    [Fact]
    public async Task Pull_WithFutureCheckpoint_ReturnsNothing()
    {
        await using (var seed = CreateContext())
        {
            seed.ProductCategories.Add(new ProductCategory { Name = "A" });
            await seed.SaveChangesAsync();
        }

        await using var db = CreateContext();
        PullResponse response = await new PullChangesQueryHandler(db)
            .Handle(new PullChangesQuery("other-device", DateTimeOffset.UtcNow.AddMinutes(5)), default);

        Assert.Empty(response.Changes);
    }
}
