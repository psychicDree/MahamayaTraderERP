using System.Net;
using System.Net.Http.Headers;

namespace MahamayaTraderERP.Desktop.Services;

/// <summary>
/// Attaches the current access token to outgoing requests and, on a 401, transparently
/// refreshes the token and retries the request once. Buffers the request body up front
/// so the retry can re-send it.
/// </summary>
public sealed class AuthTokenHandler : DelegatingHandler
{
    private readonly ITokenStore _tokenStore;
    private readonly DesktopAuthService _authService;

    public AuthTokenHandler(ITokenStore tokenStore, DesktopAuthService authService)
    {
        _tokenStore = tokenStore;
        _authService = authService;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        // Buffer the body so the request can be replayed after a refresh.
        byte[]? body = request.Content is null ? null : await request.Content.ReadAsByteArrayAsync(cancellationToken);
        List<KeyValuePair<string, IEnumerable<string>>>? contentHeaders =
            request.Content?.Headers.ToList();

        string? accessToken = await _tokenStore.GetAccessTokenAsync();
        ApplyAuthorization(request, accessToken);

        HttpResponseMessage response = await base.SendAsync(request, cancellationToken);
        if (response.StatusCode != HttpStatusCode.Unauthorized)
        {
            return response;
        }

        if (!await _authService.TryRefreshAsync(accessToken, cancellationToken))
        {
            return response;
        }

        response.Dispose();

        HttpRequestMessage retry = Clone(request, body, contentHeaders);
        ApplyAuthorization(retry, await _tokenStore.GetAccessTokenAsync());
        return await base.SendAsync(retry, cancellationToken);
    }

    private static void ApplyAuthorization(HttpRequestMessage request, string? accessToken)
    {
        request.Headers.Authorization = string.IsNullOrEmpty(accessToken)
            ? null
            : new AuthenticationHeaderValue("Bearer", accessToken);
    }

    private static HttpRequestMessage Clone(
        HttpRequestMessage request,
        byte[]? body,
        List<KeyValuePair<string, IEnumerable<string>>>? contentHeaders)
    {
        var clone = new HttpRequestMessage(request.Method, request.RequestUri) { Version = request.Version };

        foreach (var header in request.Headers)
        {
            clone.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        if (body is not null)
        {
            clone.Content = new ByteArrayContent(body);
            if (contentHeaders is not null)
            {
                foreach (var header in contentHeaders)
                {
                    clone.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
                }
            }
        }

        return clone;
    }
}
