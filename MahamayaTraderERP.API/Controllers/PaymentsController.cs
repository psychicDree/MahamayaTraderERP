using MahamayaTraderERP.Application.Authentication;
using MahamayaTraderERP.Application.Payments.Commands;
using MahamayaTraderERP.Application.Payments.Queries;
using MahamayaTraderERP.Domain.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MahamayaTraderERP.API.Controllers;

/// <summary>Endpoints for manually recorded payments.</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class PaymentsController : ControllerBase
{
    private readonly ISender _sender;

    public PaymentsController(ISender sender) => _sender = sender;

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] GetPaymentsQuery query, CancellationToken ct)
    {
        var result = await _sender.Send(query, ct);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(new { errors = result.Errors });
    }

    /// <summary>Records a payment confirmed in real life and posts it to the party's ledger.</summary>
    [HttpPost]
    [Authorize(Roles = $"{Roles.Owner},{Roles.Manager},{Roles.Accountant}")]
    public async Task<IActionResult> Record(RecordPaymentCommand command, CancellationToken ct)
    {
        Result<Guid> result = await _sender.Send(command, ct);
        return result.IsSuccess ? Ok(new { id = result.Value }) : BadRequest(new { errors = result.Errors });
    }
}
