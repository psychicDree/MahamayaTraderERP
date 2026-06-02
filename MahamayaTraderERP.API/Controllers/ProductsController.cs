using MahamayaTraderERP.Application.Authentication;
using MahamayaTraderERP.Application.Products.Commands.CreateProduct;
using MahamayaTraderERP.Application.Products.Commands.DeleteProduct;
using MahamayaTraderERP.Application.Products.Commands.UpdateProduct;
using MahamayaTraderERP.Application.Products.Queries.GetProductById;
using MahamayaTraderERP.Application.Products.Queries.SearchProducts;
using MahamayaTraderERP.Domain.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MahamayaTraderERP.API.Controllers;

/// <summary>CRUD and search endpoints for products.</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class ProductsController : ControllerBase
{
    private readonly ISender _sender;

    /// <summary>Initializes a new instance of the <see cref="ProductsController"/> class.</summary>
    public ProductsController(ISender sender)
    {
        _sender = sender;
    }

    /// <summary>Searches products with optional filters and pagination.</summary>
    [HttpGet]
    public async Task<IActionResult> Search(
        [FromQuery] SearchProductsQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(query, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(new { errors = result.Errors });
    }

    /// <summary>Gets a single product by its identifier.</summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetProductByIdQuery(id), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : NotFound(new { errors = result.Errors });
    }

    /// <summary>Creates a new product.</summary>
    [HttpPost]
    [Authorize(Roles = $"{Roles.Owner},{Roles.Manager},{Roles.Inventory}")]
    public async Task<IActionResult> Create(
        CreateProductCommand command,
        CancellationToken cancellationToken)
    {
        Result<Guid> result = await _sender.Send(command, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { id = result.Value }, new { id = result.Value })
            : BadRequest(new { errors = result.Errors });
    }

    /// <summary>Updates an existing product.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = $"{Roles.Owner},{Roles.Manager},{Roles.Inventory}")]
    public async Task<IActionResult> Update(
        Guid id,
        UpdateProductCommand command,
        CancellationToken cancellationToken)
    {
        if (id != command.Id)
        {
            return BadRequest(new { errors = new[] { "Route id does not match body id." } });
        }

        Result result = await _sender.Send(command, cancellationToken);
        return result.IsSuccess ? NoContent() : BadRequest(new { errors = result.Errors });
    }

    /// <summary>Deletes a product.</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = $"{Roles.Owner},{Roles.Manager},{Roles.Inventory}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        Result result = await _sender.Send(new DeleteProductCommand(id), cancellationToken);
        return result.IsSuccess ? NoContent() : NotFound(new { errors = result.Errors });
    }
}
