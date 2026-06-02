using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Domain.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Application.Synchronization.PullChanges;

/// <summary>
/// Collects all changes (including soft-delete tombstones) newer than the caller's
/// checkpoint, excluding changes the caller's own device originated. Entities are
/// returned in dependency order (categories and brands before products) so the
/// client can apply foreign keys without violations.
/// </summary>
public sealed class PullChangesQueryHandler : IRequestHandler<PullChangesQuery, PullResponse>
{
    private readonly IApplicationDbContext _context;

    public PullChangesQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<PullResponse> Handle(PullChangesQuery request, CancellationToken cancellationToken)
    {
        var changes = new List<ChangeEnvelope>();
        changes.AddRange(await CollectAsync(_context.ProductCategories, request, cancellationToken));
        changes.AddRange(await CollectAsync(_context.Brands, request, cancellationToken));
        changes.AddRange(await CollectAsync(_context.Products, request, cancellationToken));

        return new PullResponse(changes, DateTimeOffset.UtcNow);
    }

    private static async Task<List<ChangeEnvelope>> CollectAsync<T>(
        DbSet<T> set,
        PullChangesQuery request,
        CancellationToken ct)
        where T : AuditableEntity
    {
        IQueryable<T> query = set
            .IgnoreQueryFilters()
            .Where(e => e.DeviceId == null || e.DeviceId != request.DeviceId);

        if (request.SinceUtc is { } since)
        {
            query = query.Where(e => (e.UpdatedAt ?? e.CreatedAt) > since);
        }

        List<T> entities = await query.ToListAsync(ct);
        return entities.Select(SyncEnvelopeFactory.Create).ToList();
    }
}
