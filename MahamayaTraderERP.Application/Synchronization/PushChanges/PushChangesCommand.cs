using MediatR;

namespace MahamayaTraderERP.Application.Synchronization.PushChanges;

/// <summary>Applies a batch of client changes to the server store.</summary>
public sealed record PushChangesCommand(string DeviceId, IReadOnlyList<ChangeEnvelope> Changes)
    : IRequest<PushResponse>;
