using MahamayaTraderERP.Application.Synchronization;
using MahamayaTraderERP.Application.Synchronization.PullChanges;
using MahamayaTraderERP.Application.Synchronization.PushChanges;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MahamayaTraderERP.API.Controllers;

/// <summary>Offline synchronization endpoints consumed by the desktop client.</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class SyncController : ControllerBase
{
    private readonly ISender _sender;

    public SyncController(ISender sender)
    {
        _sender = sender;
    }

    /// <summary>Uploads locally-made changes; returns accepted ids and conflicts.</summary>
    [HttpPost("push")]
    [ProducesResponseType(typeof(PushResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PushResponse>> Push(PushRequest request, CancellationToken cancellationToken)
    {
        PushResponse response = await _sender.Send(
            new PushChangesCommand(request.DeviceId, request.Changes), cancellationToken);
        return Ok(response);
    }

    /// <summary>Downloads server changes newer than the caller's checkpoint.</summary>
    [HttpPost("pull")]
    [ProducesResponseType(typeof(PullResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PullResponse>> Pull(PullRequest request, CancellationToken cancellationToken)
    {
        PullResponse response = await _sender.Send(
            new PullChangesQuery(request.DeviceId, request.SinceUtc), cancellationToken);
        return Ok(response);
    }
}
