using MediatR;

namespace MahamayaTraderERP.Application.Synchronization.PullChanges;

/// <summary>Returns server changes newer than the caller's checkpoint, excluding its own.</summary>
public sealed record PullChangesQuery(string DeviceId, DateTimeOffset? SinceUtc)
    : IRequest<PullResponse>;
