using MahamayaTraderERP.Application.Sales.Commands;
using MahamayaTraderERP.Application.Sales.Queries;
using MahamayaTraderERP.Domain.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MahamayaTraderERP.API.Controllers;

/// <summary>Sales order endpoints.</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class SalesOrdersController : ControllerBase
{
    private readonly ISender _sender;

    public SalesOrdersController(ISender sender) => _sender = sender;

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] GetSalesOrdersQuery query, CancellationToken ct)
    {
        var result = await _sender.Send(query, ct);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(new { errors = result.Errors });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await _sender.Send(new GetSalesOrderByIdQuery(id), ct);
        return result.IsSuccess ? Ok(result.Value) : NotFound(new { errors = result.Errors });
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateSalesOrderCommand command, CancellationToken ct)
    {
        Result<Guid> result = await _sender.Send(command, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { id = result.Value }, new { id = result.Value })
            : BadRequest(new { errors = result.Errors });
    }

    /// <summary>Confirms a draft sales order.</summary>
    [HttpPost("{id:guid}/confirm")]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken ct)
        => ToResponse(await _sender.Send(new ConfirmSalesOrderCommand(id), ct));

    /// <summary>Fulfills a confirmed sales order, stocking out its lines.</summary>
    [HttpPost("{id:guid}/fulfill")]
    public async Task<IActionResult> Fulfill(Guid id, CancellationToken ct)
        => ToResponse(await _sender.Send(new FulfillSalesOrderCommand(id), ct));

    /// <summary>Cancels a sales order that has not been fulfilled.</summary>
    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
        => ToResponse(await _sender.Send(new CancelSalesOrderCommand(id), ct));

    private IActionResult ToResponse(Result result)
        => result.IsSuccess ? NoContent() : BadRequest(new { errors = result.Errors });
}
