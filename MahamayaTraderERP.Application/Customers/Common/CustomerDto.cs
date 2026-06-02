using System.Linq.Expressions;
using MahamayaTraderERP.Domain.Entities;

namespace MahamayaTraderERP.Application.Customers.Common;

/// <summary>A read model describing a customer.</summary>
public sealed record CustomerDto(
    Guid Id,
    string Name,
    string? ContactPerson,
    string? Email,
    string? Phone,
    string? Address,
    decimal CreditLimit,
    decimal OpeningBalance,
    bool IsActive)
{
    /// <summary>EF Core-translatable projection from <see cref="Customer"/>.</summary>
    public static readonly Expression<Func<Customer, CustomerDto>> Projection = c => new CustomerDto(
        c.Id, c.Name, c.ContactPerson, c.Email, c.Phone, c.Address, c.CreditLimit, c.OpeningBalance, c.IsActive);
}
