using MahamayaTraderERP.Application.Purchases.Commands;
using MahamayaTraderERP.Application.Purchases.Queries;
using MahamayaTraderERP.Domain.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MahamayaTraderERP.API.Controllers;

/// <summary>Purchase order endpoints.</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class PurchaseOrdersController : ControllerBase
{
    private readonly ISender _sender;

    public PurchaseOrdersController(ISender sender) => _sender = sender;

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] GetPurchaseOrdersQuery query, CancellationToken ct)
    {
        var result = await _sender.Send(query, ct);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(new { errors = result.Errors });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await _sender.Send(new GetPurchaseOrderByIdQuery(id), ct);
        return result.IsSuccess ? Ok(result.Value) : NotFound(new { errors = result.Errors });
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreatePurchaseOrderCommand command, CancellationToken ct)
    {
        Result<Guid> result = await _sender.Send(command, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { id = result.Value }, new { id = result.Value })
            : BadRequest(new { errors = result.Errors });
    }

    /// <summary>Approves a draft purchase order.</summary>
    [HttpPost("{id:guid}/approve")]
    public async Task<IActionResult> Approve(Guid id, CancellationToken ct)
        => ToResponse(await _sender.Send(new ApprovePurchaseOrderCommand(id), ct));

    /// <summary>Receives an approved purchase order, stocking in its lines.</summary>
    [HttpPost("{id:guid}/receive")]
    public async Task<IActionResult> Receive(Guid id, CancellationToken ct)
        => ToResponse(await _sender.Send(new ReceivePurchaseOrderCommand(id), ct));

    /// <summary>Cancels a purchase order that has not been received.</summary>
    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
        => ToResponse(await _sender.Send(new CancelPurchaseOrderCommand(id), ct));

    private IActionResult ToResponse(Result result)
        => result.IsSuccess ? NoContent() : BadRequest(new { errors = result.Errors });
}
