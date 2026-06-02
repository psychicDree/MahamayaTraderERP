using MahamayaTraderERP.Domain.Entities;

namespace MahamayaTraderERP.Application.Inventory.Common;

/// <summary>
/// Applies a stock movement to a tracked product and produces the matching ledger
/// entry, keeping <see cref="Product.StockQuantity"/> and the
/// <see cref="InventoryTransaction"/> history in lockstep. Callers are responsible
/// for validating sufficiency before applying a stock-out.
/// </summary>
public static class StockLedger
{
    /// <summary>Applies a movement to <paramref name="product"/> and returns the ledger entry.</summary>
    public static InventoryTransaction Apply(
        Product product,
        InventoryTransactionType type,
        int quantity,
        string? reference,
        decimal? unitCost)
    {
        int change = type switch
        {
            InventoryTransactionType.StockIn => quantity,
            InventoryTransactionType.StockOut => -quantity,
            _ => quantity
        };

        product.StockQuantity += change;

        return new InventoryTransaction
        {
            ProductId = product.Id,
            Type = type,
            QuantityChange = change,
            ResultingQuantity = product.StockQuantity,
            UnitCost = unitCost,
            Reference = reference,
            OccurredAt = DateTimeOffset.UtcNow
        };
    }
}
