using MahamayaTraderERP.Application.Synchronization;

namespace MahamayaTraderERP.Offline.Sync;

/// <summary>The transport used to exchange changes with the server's sync endpoints.</summary>
public interface ISyncApiClient
{
    /// <summary>Uploads locally-made changes and returns accepted ids and conflicts.</summary>
    Task<PushResponse> PushAsync(PushRequest request, CancellationToken cancellationToken = default);

    /// <summary>Downloads server changes newer than the request's checkpoint.</summary>
    Task<PullResponse> PullAsync(PullRequest request, CancellationToken cancellationToken = default);
}
