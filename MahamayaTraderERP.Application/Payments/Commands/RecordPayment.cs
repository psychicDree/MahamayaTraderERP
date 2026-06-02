using FluentValidation;
using MahamayaTraderERP.Application.Common.Interfaces;
using MahamayaTraderERP.Application.Ledgers.Common;
using MahamayaTraderERP.Domain.Common;
using MahamayaTraderERP.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace MahamayaTraderERP.Application.Payments.Commands;

/// <summary>
/// Records a payment that the operator has confirmed in real life (cash, bank, UPI,
/// etc.). Posts a matching ledger entry that reduces the party's outstanding balance.
/// </summary>
public sealed record RecordPaymentCommand(
    PartyType PartyType,
    Guid PartyId,
    decimal Amount,
    PaymentMethod Method,
    DateTimeOffset? PaymentDate = null,
    string? Reference = null,
    string? Notes = null) : IRequest<Result<Guid>>;

/// <summary>Validates <see cref="RecordPaymentCommand"/>.</summary>
public sealed class RecordPaymentCommandValidator : AbstractValidator<RecordPaymentCommand>
{
    public RecordPaymentCommandValidator()
    {
        RuleFor(x => x.PartyId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.Reference).MaximumLength(100);
    }
}

/// <summary>Handles <see cref="RecordPaymentCommand"/>.</summary>
public sealed class RecordPaymentCommandHandler : IRequestHandler<RecordPaymentCommand, Result<Guid>>
{
    private readonly IApplicationDbContext _context;

    public RecordPaymentCommandHandler(IApplicationDbContext context) => _context = context;

    public async Task<Result<Guid>> Handle(RecordPaymentCommand request, CancellationToken cancellationToken)
    {
        bool partyExists = request.PartyType == PartyType.Customer
            ? await _context.Customers.AnyAsync(c => c.Id == request.PartyId, cancellationToken)
            : await _context.Suppliers.AnyAsync(s => s.Id == request.PartyId, cancellationToken);

        if (!partyExists)
        {
            return Result<Guid>.Failure($"{request.PartyType} '{request.PartyId}' was not found.");
        }

        DateTimeOffset when = request.PaymentDate ?? DateTimeOffset.UtcNow;
        var payment = new Payment
        {
            PaymentNumber = $"PAY-{DateTimeOffset.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
            PartyType = request.PartyType,
            PartyId = request.PartyId,
            Amount = request.Amount,
            Method = request.Method,
            PaymentDate = when,
            Reference = request.Reference,
            Notes = request.Notes
        };

        _context.Payments.Add(payment);

        // A payment reduces the party's outstanding balance.
        _context.LedgerEntries.Add(LedgerEntryFactory.Create(
            request.PartyType, request.PartyId, LedgerEntryType.Payment,
            -request.Amount, payment.PaymentNumber, when));

        await _context.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(payment.Id);
    }
}
