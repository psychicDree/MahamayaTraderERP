using MahamayaTraderERP.Application.Authentication;
using MahamayaTraderERP.Application.Returns.Commands;
using MahamayaTraderERP.Application.Returns.Queries;
using MahamayaTraderERP.Domain.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MahamayaTraderERP.API.Controllers;

/// <summary>Customer and supplier return endpoints.</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class ReturnsController : ControllerBase
{
    private readonly ISender _sender;

    public ReturnsController(ISender sender) => _sender = sender;

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] GetReturnsQuery query, CancellationToken ct)
    {
        var result = await _sender.Send(query, ct);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(new { errors = result.Errors });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await _sender.Send(new GetReturnByIdQuery(id), ct);
        return result.IsSuccess ? Ok(result.Value) : NotFound(new { errors = result.Errors });
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateReturnCommand command, CancellationToken ct)
    {
        Result<Guid> result = await _sender.Send(command, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { id = result.Value }, new { id = result.Value })
            : BadRequest(new { errors = result.Errors });
    }

    /// <summary>Approves a pending return and reconciles inventory.</summary>
    [HttpPost("{id:guid}/approve")]
    [Authorize(Roles = $"{Roles.Owner},{Roles.Manager},{Roles.Inventory}")]
    public async Task<IActionResult> Approve(Guid id, CancellationToken ct)
    {
        Result result = await _sender.Send(new ApproveReturnCommand(id), ct);
        return result.IsSuccess ? NoContent() : BadRequest(new { errors = result.Errors });
    }

    /// <summary>Rejects a pending return.</summary>
    [HttpPost("{id:guid}/reject")]
    [Authorize(Roles = $"{Roles.Owner},{Roles.Manager}")]
    public async Task<IActionResult> Reject(Guid id, CancellationToken ct)
    {
        Result result = await _sender.Send(new RejectReturnCommand(id), ct);
        return result.IsSuccess ? NoContent() : BadRequest(new { errors = result.Errors });
    }
}
