using System.Linq.Expressions;
using MahamayaTraderERP.Domain.Entities;

namespace MahamayaTraderERP.Application.Sales.Common;

/// <summary>A read model for a sales order line.</summary>
public sealed record SalesOrderLineDto(
    Guid Id,
    Guid ProductId,
    string? ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal);

/// <summary>A read model for a sales order with its lines.</summary>
public sealed record SalesOrderDto(
    Guid Id,
    string OrderNumber,
    Guid CustomerId,
    string? CustomerName,
    SalesOrderStatus Status,
    DateTimeOffset OrderDate,
    decimal TotalAmount,
    string? Notes,
    IReadOnlyList<SalesOrderLineDto> Lines)
{
    /// <summary>EF Core-translatable projection from <see cref="SalesOrder"/>.</summary>
    public static readonly Expression<Func<SalesOrder, SalesOrderDto>> Projection = o => new SalesOrderDto(
        o.Id,
        o.OrderNumber,
        o.CustomerId,
        o.Customer != null ? o.Customer.Name : null,
        o.Status,
        o.OrderDate,
        o.TotalAmount,
        o.Notes,
        o.Lines.Select(l => new SalesOrderLineDto(
            l.Id, l.ProductId, l.Product != null ? l.Product.Name : null, l.Quantity, l.UnitPrice, l.LineTotal)).ToList());
}
