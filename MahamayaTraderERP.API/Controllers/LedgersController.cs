using MahamayaTraderERP.Application.Authentication;
using MahamayaTraderERP.Application.Ledgers.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;

namespace MahamayaTraderERP.API.Controllers;

/// <summary>Customer/supplier ledgers and outstanding balance summaries.</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = $"{Roles.Owner},{Roles.Manager},{Roles.Accountant}")]
public sealed class LedgersController : ControllerBase
{
    private readonly ISender _sender;

    public LedgersController(ISender sender) => _sender = sender;

    /// <summary>Returns a customer's ledger with running and outstanding balances.</summary>
    [HttpGet("customers/{customerId:guid}")]
    public async Task<IActionResult> CustomerLedger(Guid customerId, CancellationToken ct)
    {
        var result = await _sender.Send(new GetCustomerLedgerQuery(customerId), ct);
        return result.IsSuccess ? Ok(result.Value) : NotFound(new { errors = result.Errors });
    }

    /// <summary>Returns a supplier's ledger with running and outstanding balances.</summary>
    [HttpGet("suppliers/{supplierId:guid}")]
    public async Task<IActionResult> SupplierLedger(Guid supplierId, CancellationToken ct)
    {
        var result = await _sender.Send(new GetSupplierLedgerQuery(supplierId), ct);
        return result.IsSuccess ? Ok(result.Value) : NotFound(new { errors = result.Errors });
    }

    /// <summary>Lists customers with an outstanding receivable.</summary>
    [HttpGet("receivables")]
    public async Task<IActionResult> Receivables(CancellationToken ct)
    {
        var result = await _sender.Send(new GetReceivablesQuery(), ct);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(new { errors = result.Errors });
    }

    /// <summary>Lists suppliers with an outstanding payable.</summary>
    [HttpGet("payables")]
    public async Task<IActionResult> Payables(CancellationToken ct)
    {
        var result = await _sender.Send(new GetPayablesQuery(), ct);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(new { errors = result.Errors });
    }
}
