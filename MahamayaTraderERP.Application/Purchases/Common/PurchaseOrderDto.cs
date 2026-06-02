using System.Linq.Expressions;
using MahamayaTraderERP.Domain.Entities;

namespace MahamayaTraderERP.Application.Purchases.Common;

/// <summary>A read model for a purchase order line.</summary>
public sealed record PurchaseOrderLineDto(
    Guid Id,
    Guid ProductId,
    string? ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal);

/// <summary>A read model for a purchase order with its lines.</summary>
public sealed record PurchaseOrderDto(
    Guid Id,
    string OrderNumber,
    Guid SupplierId,
    string? SupplierName,
    PurchaseOrderStatus Status,
    DateTimeOffset OrderDate,
    DateTimeOffset? ExpectedDate,
    decimal TotalAmount,
    string? Notes,
    IReadOnlyList<PurchaseOrderLineDto> Lines)
{
    /// <summary>EF Core-translatable projection from <see cref="PurchaseOrder"/>.</summary>
    public static readonly Expression<Func<PurchaseOrder, PurchaseOrderDto>> Projection = o => new PurchaseOrderDto(
        o.Id,
        o.OrderNumber,
        o.SupplierId,
        o.Supplier != null ? o.Supplier.Name : null,
        o.Status,
        o.OrderDate,
        o.ExpectedDate,
        o.TotalAmount,
        o.Notes,
        o.Lines.Select(l => new PurchaseOrderLineDto(
            l.Id, l.ProductId, l.Product != null ? l.Product.Name : null, l.Quantity, l.UnitPrice, l.LineTotal)).ToList());
}
