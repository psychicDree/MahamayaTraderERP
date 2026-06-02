using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Application.Common.Models;
using MahamayaTraderERP.Application.Customers.Common;
using MahamayaTraderERP.Domain.Common;
using MahamayaTraderERP.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Application.Customers.Queries;

/// <summary>Retrieves a single customer by id.</summary>
public sealed record GetCustomerByIdQuery(Guid Id) : IRequest<Result<CustomerDto>>;

/// <summary>Searches customers with optional text filter and pagination.</summary>
public sealed record SearchCustomersQuery(
    string? SearchTerm = null,
    bool? IsActive = null,
    int PageNumber = 1,
    int PageSize = 20) : IRequest<Result<PagedResult<CustomerDto>>>;

/// <summary>Handles <see cref="GetCustomerByIdQuery"/>.</summary>
public sealed class GetCustomerByIdQueryHandler : IRequestHandler<GetCustomerByIdQuery, Result<CustomerDto>>
{
    private readonly IApplicationDbContext _context;

    public GetCustomerByIdQueryHandler(IApplicationDbContext context) => _context = context;

    public async Task<Result<CustomerDto>> Handle(GetCustomerByIdQuery request, CancellationToken cancellationToken)
    {
        CustomerDto? customer = await _context.Customers
            .AsNoTracking()
            .Where(c => c.Id == request.Id)
            .Select(CustomerDto.Projection)
            .FirstOrDefaultAsync(cancellationToken);

        return customer is null
            ? Result<CustomerDto>.Failure($"Customer '{request.Id}' was not found.")
            : Result<CustomerDto>.Success(customer);
    }
}

/// <summary>Handles <see cref="SearchCustomersQuery"/>.</summary>
public sealed class SearchCustomersQueryHandler
    : IRequestHandler<SearchCustomersQuery, Result<PagedResult<CustomerDto>>>
{
    private const int MaxPageSize = 100;
    private readonly IApplicationDbContext _context;

    public SearchCustomersQueryHandler(IApplicationDbContext context) => _context = context;

    public async Task<Result<PagedResult<CustomerDto>>> Handle(
        SearchCustomersQuery request, CancellationToken cancellationToken)
    {
        int pageNumber = request.PageNumber < 1 ? 1 : request.PageNumber;
        int pageSize = request.PageSize is < 1 or > MaxPageSize ? MaxPageSize : request.PageSize;

        IQueryable<Customer> query = _context.Customers.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            string term = request.SearchTerm.Trim().ToLower();
            query = query.Where(c =>
                c.Name.ToLower().Contains(term) ||
                (c.ContactPerson != null && c.ContactPerson.ToLower().Contains(term)));
        }

        if (request.IsActive is { } isActive)
        {
            query = query.Where(c => c.IsActive == isActive);
        }

        int total = await query.CountAsync(cancellationToken);
        List<CustomerDto> items = await query
            .OrderBy(c => c.Name)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(CustomerDto.Projection)
            .ToListAsync(cancellationToken);

        return Result<PagedResult<CustomerDto>>.Success(
            new PagedResult<CustomerDto>(items, pageNumber, pageSize, total));
    }
}
