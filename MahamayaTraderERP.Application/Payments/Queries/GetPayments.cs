using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Application.Common.Models;
using MahamayaTraderERP.Application.Payments.Common;
using MahamayaTraderERP.Domain.Common;
using MahamayaTraderERP.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Application.Payments.Queries;

/// <summary>Lists payments, optionally filtered by party, paginated (most recent first).</summary>
public sealed record GetPaymentsQuery(
    PartyType? PartyType = null,
    Guid? PartyId = null,
    int PageNumber = 1,
    int PageSize = 20) : IRequest<Result<PagedResult<PaymentDto>>>;

/// <summary>Handles <see cref="GetPaymentsQuery"/>.</summary>
public sealed class GetPaymentsQueryHandler : IRequestHandler<GetPaymentsQuery, Result<PagedResult<PaymentDto>>>
{
    private const int MaxPageSize = 100;
    private readonly IApplicationDbContext _context;

    public GetPaymentsQueryHandler(IApplicationDbContext context) => _context = context;

    public async Task<Result<PagedResult<PaymentDto>>> Handle(
        GetPaymentsQuery request, CancellationToken cancellationToken)
    {
        int pageNumber = request.PageNumber < 1 ? 1 : request.PageNumber;
        int pageSize = request.PageSize is < 1 or > MaxPageSize ? MaxPageSize : request.PageSize;

        IQueryable<Payment> query = _context.Payments.AsNoTracking();

        if (request.PartyType is { } partyType)
        {
            query = query.Where(p => p.PartyType == partyType);
        }

        if (request.PartyId is { } partyId)
        {
            query = query.Where(p => p.PartyId == partyId);
        }

        int total = await query.CountAsync(cancellationToken);
        List<PaymentDto> items = await query
            .OrderByDescending(p => p.PaymentDate)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(PaymentDto.Projection)
            .ToListAsync(cancellationToken);

        return Result<PagedResult<PaymentDto>>.Success(
            new PagedResult<PaymentDto>(items, pageNumber, pageSize, total));
    }
}
