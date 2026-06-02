using System.Linq.Expressions;
using MahamayaTraderERP.Domain.Entities;

namespace MahamayaTraderERP.Application.Payments.Common;

/// <summary>A read model describing a recorded payment.</summary>
public sealed record PaymentDto(
    Guid Id,
    string PaymentNumber,
    PartyType PartyType,
    Guid PartyId,
    decimal Amount,
    PaymentMethod Method,
    DateTimeOffset PaymentDate,
    string? Reference,
    string? Notes)
{
    /// <summary>EF Core-translatable projection from <see cref="Payment"/>.</summary>
    public static readonly Expression<Func<Payment, PaymentDto>> Projection = p => new PaymentDto(
        p.Id, p.PaymentNumber, p.PartyType, p.PartyId, p.Amount, p.Method, p.PaymentDate, p.Reference, p.Notes);
}
