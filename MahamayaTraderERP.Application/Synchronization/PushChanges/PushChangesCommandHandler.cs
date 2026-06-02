using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Domain.Common;
using MahamayaTraderERP.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Application.Synchronization.PushChanges;

/// <summary>
/// Applies uploaded client changes to the server database using last-write-wins by
/// modification time. Audit/version stamping is suppressed so the originating values
/// are preserved. Changes the server already has a newer version of are reported as
/// conflicts and not applied.
/// </summary>
public sealed class PushChangesCommandHandler : IRequestHandler<PushChangesCommand, PushResponse>
{
    private readonly IApplicationDbContext _context;

    public PushChangesCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<PushResponse> Handle(PushChangesCommand request, CancellationToken cancellationToken)
    {
        var accepted = new List<Guid>();
        var conflicts = new List<SyncConflict>();

        _context.SuppressAuditStamping = true;
        try
        {
            foreach (ChangeEnvelope change in request.Changes)
            {
                if (await TryApplyAsync(change, conflicts, cancellationToken))
                {
                    accepted.Add(change.EntityId);
                }
            }

            await _context.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            _context.SuppressAuditStamping = false;
        }

        return new PushResponse(accepted, conflicts);
    }

    private Task<bool> TryApplyAsync(ChangeEnvelope change, List<SyncConflict> conflicts, CancellationToken ct)
        => change.EntityType switch
        {
            nameof(ProductCategory) => ApplyAsync(_context.ProductCategories, change, conflicts, ct),
            nameof(Brand) => ApplyAsync(_context.Brands, change, conflicts, ct),
            nameof(Product) => ApplyAsync(_context.Products, change, conflicts, ct),
            _ => Task.FromResult(false)
        };

    private async Task<bool> ApplyAsync<T>(
        DbSet<T> set,
        ChangeEnvelope change,
        List<SyncConflict> conflicts,
        CancellationToken ct)
        where T : AuditableEntity
    {
        var incoming = (T)SyncJson.Deserialize(change.PayloadJson, typeof(T))!;

        // FindAsync bypasses query filters, so soft-deleted rows are matched too.
        T? existing = await set.FindAsync(new object[] { change.EntityId }, ct);

        if (existing is null)
        {
            set.Add(incoming);
            return true;
        }

        DateTimeOffset existingTime = existing.UpdatedAt ?? existing.CreatedAt;
        if (change.ModifiedAtUtc >= existingTime)
        {
            _context.Entry(existing).CurrentValues.SetValues(incoming);
            return true;
        }

        conflicts.Add(new SyncConflict(change.EntityType, change.EntityId, existing.Version,
            SyncEnvelopeFactory.Create(existing)));
        return false;
    }
}
