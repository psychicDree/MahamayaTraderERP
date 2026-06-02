using System.Linq.Expressions;
using MahamayaTraderERP.Domain.Entities;

namespace MahamayaTraderERP.Application.Inventory.Common;

/// <summary>A read model describing one stock movement.</summary>
public sealed record InventoryTransactionDto(
    Guid Id,
    Guid ProductId,
    string? ProductName,
    InventoryTransactionType Type,
    int QuantityChange,
    int ResultingQuantity,
    decimal? UnitCost,
    string? Reference,
    string? Notes,
    DateTimeOffset OccurredAt)
{
    /// <summary>EF Core-translatable projection from <see cref="InventoryTransaction"/>.</summary>
    public static readonly Expression<Func<InventoryTransaction, InventoryTransactionDto>> Projection =
        t => new InventoryTransactionDto(
            t.Id, t.ProductId, t.Product != null ? t.Product.Name : null, t.Type,
            t.QuantityChange, t.ResultingQuantity, t.UnitCost, t.Reference, t.Notes, t.OccurredAt);
}
