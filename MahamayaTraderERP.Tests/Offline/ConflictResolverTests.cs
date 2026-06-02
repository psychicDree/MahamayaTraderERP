using MahamayaTraderERP.Application.Synchronization;
using MahamayaTraderERP.Domain.Entities;
using MahamayaTraderERP.Offline.Sync;

namespace MahamayaTraderERP.Tests.Offline;

public class ConflictResolverTests
{
    private readonly LastWriteWinsConflictResolver _resolver = new();

    private static ChangeEnvelope Incoming(DateTimeOffset modifiedAt, long version) =>
        new(nameof(ProductCategory), Guid.NewGuid(), SyncOperation.Update, "{}", version, "remote", modifiedAt);

    [Fact]
    public void RemoteNewer_AcceptsRemote()
    {
        var local = new ProductCategory { Name = "x", UpdatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), Version = 3 };
        var incoming = Incoming(new DateTimeOffset(2026, 2, 1, 0, 0, 0, TimeSpan.Zero), 2);

        Assert.Equal(ConflictResolution.AcceptRemote, _resolver.Resolve(local, incoming));
    }

    [Fact]
    public void LocalNewer_KeepsLocal()
    {
        var local = new ProductCategory { Name = "x", UpdatedAt = new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.Zero), Version = 1 };
        var incoming = Incoming(new DateTimeOffset(2026, 2, 1, 0, 0, 0, TimeSpan.Zero), 9);

        Assert.Equal(ConflictResolution.KeepLocal, _resolver.Resolve(local, incoming));
    }

    [Fact]
    public void SameTimestamp_HigherVersionWins()
    {
        var when = new DateTimeOffset(2026, 2, 1, 0, 0, 0, TimeSpan.Zero);
        var local = new ProductCategory { Name = "x", UpdatedAt = when, Version = 4 };
        var incoming = Incoming(when, 5);

        Assert.Equal(ConflictResolution.AcceptRemote, _resolver.Resolve(local, incoming));
    }
}
