using System.Linq.Expressions;
using MahamayaTraderERP.Domain.Entities;

namespace MahamayaTraderERP.Application.Returns.Common;

/// <summary>A read model for a return line.</summary>
public sealed record ReturnLineDto(
    Guid Id,
    Guid ProductId,
    string? ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal,
    ReturnLineCondition Condition);

/// <summary>A read model for a return document with its lines.</summary>
public sealed record ReturnDto(
    Guid Id,
    string ReturnNumber,
    ReturnType Type,
    ReturnStatus Status,
    Guid? CustomerId,
    Guid? SupplierId,
    string? PartyName,
    Guid? SalesOrderId,
    Guid? PurchaseOrderId,
    DateTimeOffset ReturnDate,
    decimal TotalAmount,
    string? Reason,
    IReadOnlyList<ReturnLineDto> Lines)
{
    /// <summary>EF Core-translatable projection from <see cref="ReturnOrder"/>.</summary>
    public static readonly Expression<Func<ReturnOrder, ReturnDto>> Projection = r => new ReturnDto(
        r.Id,
        r.ReturnNumber,
        r.Type,
        r.Status,
        r.CustomerId,
        r.SupplierId,
        r.Customer != null ? r.Customer.Name : (r.Supplier != null ? r.Supplier.Name : null),
        r.SalesOrderId,
        r.PurchaseOrderId,
        r.ReturnDate,
        r.TotalAmount,
        r.Reason,
        r.Lines.Select(l => new ReturnLineDto(
            l.Id, l.ProductId, l.Product != null ? l.Product.Name : null,
            l.Quantity, l.UnitPrice, l.LineTotal, l.Condition)).ToList());
}
