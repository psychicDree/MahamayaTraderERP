using MahamayaTraderERP.Application.Synchronization;
using MahamayaTraderERP.Domain.Entities;
using MahamayaTraderERP.Offline.Sync;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Tests.Offline;

public class LocalDbContextTests : OfflineTestBase
{
    [Fact]
    public async Task Creating_Entity_EnqueuesOutboxEntry_AndStampsSyncMetadata()
    {
        var categoryId = Guid.NewGuid();
        await using (var db = CreateContext())
        {
            db.ProductCategories.Add(new ProductCategory { Id = categoryId, Name = "Fasteners" });
            await db.SaveChangesAsync();
        }

        await using (var db = CreateContext())
        {
            var category = await db.ProductCategories.SingleAsync();
            Assert.Equal(1, category.Version);
            Assert.Equal(DeviceId, category.DeviceId);

            OutboxEntry entry = await db.Outbox.SingleAsync();
            Assert.Equal(nameof(ProductCategory), entry.EntityType);
            Assert.Equal(categoryId, entry.EntityId);
            Assert.Equal(SyncOperation.Create, entry.Operation);
            Assert.Equal(OutboxEntryState.Pending, entry.State);
        }
    }

    [Fact]
    public async Task Updating_Entity_IncrementsVersion_AndEnqueuesUpdate()
    {
        var categoryId = Guid.NewGuid();
        await using (var db = CreateContext())
        {
            db.ProductCategories.Add(new ProductCategory { Id = categoryId, Name = "Pipes" });
            await db.SaveChangesAsync();
        }

        await using (var db = CreateContext())
        {
            var category = await db.ProductCategories.SingleAsync();
            category.Name = "PVC Pipes";
            await db.SaveChangesAsync();
        }

        await using (var db = CreateContext())
        {
            var category = await db.ProductCategories.SingleAsync();
            Assert.Equal(2, category.Version);

            Assert.Equal(2, await db.Outbox.CountAsync());
            Assert.Equal(SyncOperation.Update, await db.Outbox.OrderByDescending(o => o.CreatedAt).Select(o => o.Operation).FirstAsync());
        }
    }

    [Fact]
    public async Task Deleting_Entity_SoftDeletes_AndEnqueuesDelete()
    {
        var categoryId = Guid.NewGuid();
        await using (var db = CreateContext())
        {
            db.ProductCategories.Add(new ProductCategory { Id = categoryId, Name = "Tools" });
            await db.SaveChangesAsync();
        }

        await using (var db = CreateContext())
        {
            var category = await db.ProductCategories.SingleAsync();
            db.ProductCategories.Remove(category);
            await db.SaveChangesAsync();
        }

        await using (var db = CreateContext())
        {
            // Excluded by the soft-delete query filter...
            Assert.Empty(await db.ProductCategories.ToListAsync());
            // ...but the row is retained and flagged.
            var deleted = await db.ProductCategories.IgnoreQueryFilters().SingleAsync();
            Assert.True(deleted.IsDeleted);

            Assert.Equal(SyncOperation.Delete, await db.Outbox.OrderByDescending(o => o.CreatedAt).Select(o => o.Operation).FirstAsync());
        }
    }
}
