using System.Linq.Expressions;
using MahamayaTraderERP.Domain.Entities;

namespace MahamayaTraderERP.Application.Suppliers.Common;

/// <summary>A read model describing a supplier.</summary>
public sealed record SupplierDto(
    Guid Id,
    string Name,
    string? ContactPerson,
    string? Email,
    string? Phone,
    string? Address,
    string? TaxNumber,
    decimal OpeningBalance,
    bool IsActive)
{
    /// <summary>EF Core-translatable projection from <see cref="Supplier"/>.</summary>
    public static readonly Expression<Func<Supplier, SupplierDto>> Projection = s => new SupplierDto(
        s.Id, s.Name, s.ContactPerson, s.Email, s.Phone, s.Address, s.TaxNumber, s.OpeningBalance, s.IsActive);
}
