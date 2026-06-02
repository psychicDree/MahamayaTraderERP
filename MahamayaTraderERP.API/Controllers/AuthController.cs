using MahamayaTraderERP.Application.Authentication.Commands.Login;
using MahamayaTraderERP.Application.Authentication.Commands.RefreshToken;
using MahamayaTraderERP.Application.Authentication.Commands.Register;
using MahamayaTraderERP.Application.Authentication.Commands.RevokeToken;
using MahamayaTraderERP.Application.Authentication.Models;
using MahamayaTraderERP.Domain.Common;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace MahamayaTraderERP.API.Controllers;

/// <summary>Endpoints for registration, login, and token lifecycle.</summary>
[ApiController]
[Route("api/[controller]")]
public sealed class AuthController : ControllerBase
{
    private readonly ISender _sender;

    /// <summary>Initializes a new instance of the <see cref="AuthController"/> class.</summary>
    public AuthController(ISender sender)
    {
        _sender = sender;
    }

    /// <summary>Registers a new user account and returns access + refresh tokens.</summary>
    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        Result<AuthResult> result = await _sender.Send(new RegisterCommand(request), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(new { errors = result.Errors });
    }

    /// <summary>Authenticates a user and returns access + refresh tokens.</summary>
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        Result<AuthResult> result = await _sender.Send(new LoginCommand(request), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : Unauthorized(new { errors = result.Errors });
    }

    /// <summary>Exchanges a refresh token for a new access/refresh token pair.</summary>
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(AuthResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh(RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        Result<AuthResult> result = await _sender.Send(new RefreshTokenCommand(request.RefreshToken), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : Unauthorized(new { errors = result.Errors });
    }

    /// <summary>Revokes a refresh token (logout).</summary>
    [HttpPost("revoke")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Revoke(RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        Result result = await _sender.Send(new RevokeTokenCommand(request.RefreshToken), cancellationToken);
        return result.IsSuccess ? NoContent() : BadRequest(new { errors = result.Errors });
    }
}
