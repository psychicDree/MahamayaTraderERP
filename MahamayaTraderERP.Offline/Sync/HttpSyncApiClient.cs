using System.Net.Http.Json;
using MahamayaTraderERP.Application.Synchronization;

namespace MahamayaTraderERP.Offline.Sync;

/// <summary>
/// <see cref="ISyncApiClient"/> backed by the server's REST sync endpoints
/// (<c>POST api/sync/push</c> and <c>POST api/sync/pull</c>). The bearer token, if
/// any, is expected to be configured on the supplied <see cref="HttpClient"/>.
/// </summary>
public sealed class HttpSyncApiClient : ISyncApiClient
{
    private readonly HttpClient _httpClient;

    /// <summary>Initializes a new instance of the <see cref="HttpSyncApiClient"/> class.</summary>
    public HttpSyncApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    /// <inheritdoc />
    public async Task<PushResponse> PushAsync(PushRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.PostAsJsonAsync("api/sync/push", request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<PushResponse>(cancellationToken))
            ?? new PushResponse(Array.Empty<Guid>(), Array.Empty<SyncConflict>());
    }

    /// <inheritdoc />
    public async Task<PullResponse> PullAsync(PullRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.PostAsJsonAsync("api/sync/pull", request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<PullResponse>(cancellationToken))
            ?? new PullResponse(Array.Empty<ChangeEnvelope>(), DateTimeOffset.UtcNow);
    }
}
