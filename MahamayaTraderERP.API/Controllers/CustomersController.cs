using MahamayaTraderERP.Application.Customers.Commands;
using MahamayaTraderERP.Application.Customers.Queries;
using MahamayaTraderERP.Domain.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MahamayaTraderERP.API.Controllers;

/// <summary>CRUD and search endpoints for customers.</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class CustomersController : ControllerBase
{
    private readonly ISender _sender;

    public CustomersController(ISender sender) => _sender = sender;

    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] SearchCustomersQuery query, CancellationToken ct)
    {
        var result = await _sender.Send(query, ct);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(new { errors = result.Errors });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await _sender.Send(new GetCustomerByIdQuery(id), ct);
        return result.IsSuccess ? Ok(result.Value) : NotFound(new { errors = result.Errors });
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateCustomerCommand command, CancellationToken ct)
    {
        Result<Guid> result = await _sender.Send(command, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { id = result.Value }, new { id = result.Value })
            : BadRequest(new { errors = result.Errors });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateCustomerCommand command, CancellationToken ct)
    {
        if (id != command.Id)
        {
            return BadRequest(new { errors = new[] { "Route id does not match body id." } });
        }

        Result result = await _sender.Send(command, ct);
        return result.IsSuccess ? NoContent() : BadRequest(new { errors = result.Errors });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        Result result = await _sender.Send(new DeleteCustomerCommand(id), ct);
        return result.IsSuccess ? NoContent() : NotFound(new { errors = result.Errors });
    }
}
