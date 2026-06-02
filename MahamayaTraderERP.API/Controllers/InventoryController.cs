using MahamayaTraderERP.Application.Authentication;
using MahamayaTraderERP.Application.Inventory.Commands;
using MahamayaTraderERP.Application.Inventory.Queries;
using MahamayaTraderERP.Domain.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MahamayaTraderERP.API.Controllers;

/// <summary>Stock movement endpoints.</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class InventoryController : ControllerBase
{
    private readonly ISender _sender;

    public InventoryController(ISender sender) => _sender = sender;

    /// <summary>Returns the stock movement history, optionally filtered to one product.</summary>
    [HttpGet("transactions")]
    public async Task<IActionResult> GetTransactions([FromQuery] GetInventoryTransactionsQuery query, CancellationToken ct)
    {
        var result = await _sender.Send(query, ct);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(new { errors = result.Errors });
    }

    /// <summary>Records a stock movement and updates on-hand quantity.</summary>
    [HttpPost("transactions")]
    [Authorize(Roles = $"{Roles.Owner},{Roles.Manager},{Roles.Inventory}")]
    public async Task<IActionResult> Record(RecordInventoryTransactionCommand command, CancellationToken ct)
    {
        Result<Guid> result = await _sender.Send(command, ct);
        return result.IsSuccess ? Ok(new { id = result.Value }) : BadRequest(new { errors = result.Errors });
    }
}
