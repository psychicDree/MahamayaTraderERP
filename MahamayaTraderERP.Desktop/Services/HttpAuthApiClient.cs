using System.Net.Http.Json;
using MahamayaTraderERP.Application.Authentication.Models;
using MahamayaTraderERP.Domain.Common;

namespace MahamayaTraderERP.Desktop.Services;

/// <summary><see cref="IAuthApiClient"/> over the server's <c>api/auth/*</c> endpoints.</summary>
public sealed class HttpAuthApiClient : IAuthApiClient
{
    private readonly HttpClient _httpClient;

    public HttpAuthApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<Result<AuthResult>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response =
            await _httpClient.PostAsJsonAsync("api/auth/login", request, cancellationToken);
        return await ReadAuthResultAsync(response, "Login failed.", cancellationToken);
    }

    public async Task<Result<AuthResult>> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(
            "api/auth/refresh", new RefreshTokenRequest(refreshToken), cancellationToken);
        return await ReadAuthResultAsync(response, "Session expired. Please sign in again.", cancellationToken);
    }

    public async Task RevokeAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        try
        {
            using HttpResponseMessage _ = await _httpClient.PostAsJsonAsync(
                "api/auth/revoke", new RefreshTokenRequest(refreshToken), cancellationToken);
        }
        catch
        {
            // Logout is best-effort; ignore transport failures.
        }
    }

    private static async Task<Result<AuthResult>> ReadAuthResultAsync(
        HttpResponseMessage response, string failureMessage, CancellationToken cancellationToken)
    {
        if (!response.IsSuccessStatusCode)
        {
            return Result<AuthResult>.Failure(failureMessage);
        }

        AuthResult? value = await response.Content.ReadFromJsonAsync<AuthResult>(cancellationToken);
        return value is null
            ? Result<AuthResult>.Failure(failureMessage)
            : Result<AuthResult>.Success(value);
    }
}
