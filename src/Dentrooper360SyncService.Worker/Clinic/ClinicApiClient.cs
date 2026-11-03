using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Dentrooper360SyncService.Clinic.Auth;

namespace Dentrooper360SyncService.Clinic;

public sealed class ClinicApiClient(
    IHttpClientFactory httpClientFactory,
    ClinicSettings settings,
    Lazy<ICoreAuthSessionService> authSession) : IClinicApiClient
{
    public const string HttpClientName = "ClinicApi";
    public const string ApiKeyHeaderName = "X-Api-Key";

    internal static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public Task<ClinicHttpResult<CorePullResponse>> PullAsync(CorePullRequest request, CancellationToken cancellationToken) =>
        SendAuthenticatedJsonAsync<CorePullRequest, CorePullResponse>(
            HttpMethod.Post,
            "api/sync/core/pull",
            request,
            cancellationToken);

    public Task<ClinicHttpResult<CoreAckResponse>> AckAsync(CoreAckRequest request, CancellationToken cancellationToken) =>
        SendAuthenticatedJsonAsync<CoreAckRequest, CoreAckResponse>(
            HttpMethod.Post,
            "api/sync/core/ack",
            request,
            cancellationToken);

    public Task<ClinicHttpResult<VerifyCustomerResponse>> VerifyCustomerAsync(
        Guid customerId,
        string productId,
        CancellationToken cancellationToken,
        string? apiKey = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);

        var path =
            $"api/auth/verify-customer?customerId={Uri.EscapeDataString(customerId.ToString())}" +
            $"&productId={Uri.EscapeDataString(productId)}";

        return SendAsync<VerifyCustomerResponse>(
            HttpMethod.Get,
            path,
            content: null,
            apiKey: apiKey ?? settings.ApiKey,
            bearerToken: null,
            cancellationToken);
    }

    public Task<ClinicHttpResult<RefreshResponse>> RefreshAsync(
        string refreshToken,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(refreshToken);

        return SendJsonAsync<RefreshRequest, RefreshResponse>(
            HttpMethod.Post,
            "api/auth/refresh",
            new RefreshRequest { RefreshToken = refreshToken },
            apiKey: null,
            bearerToken: null,
            cancellationToken);
    }

    private async Task<ClinicHttpResult<TResponse>> SendAuthenticatedJsonAsync<TRequest, TResponse>(
        HttpMethod method,
        string path,
        TRequest body,
        CancellationToken cancellationToken)
    {
        var tokenResult = await authSession.Value.GetAccessTokenAsync(cancellationToken);
        if (!tokenResult.Succeeded || string.IsNullOrWhiteSpace(tokenResult.AccessToken))
        {
            return new ClinicHttpResult<TResponse>(
                false,
                0,
                default,
                tokenResult.ErrorMessage ?? "Clinic access token is unavailable.");
        }

        var first = await SendJsonAsync<TRequest, TResponse>(
            method,
            path,
            body,
            apiKey: null,
            bearerToken: tokenResult.AccessToken,
            cancellationToken);

        if (first.StatusCode != (int)HttpStatusCode.Unauthorized)
        {
            return first;
        }

        var reauthenticated = await authSession.Value.ForceReauthenticateAsync(cancellationToken);
        if (!reauthenticated.Succeeded)
        {
            return new ClinicHttpResult<TResponse>(
                false,
                first.StatusCode,
                first.Data,
                reauthenticated.ErrorMessage ?? first.ErrorMessage ?? "Clinic authentication failed.");
        }

        tokenResult = await authSession.Value.GetAccessTokenAsync(cancellationToken);
        if (!tokenResult.Succeeded || string.IsNullOrWhiteSpace(tokenResult.AccessToken))
        {
            return new ClinicHttpResult<TResponse>(
                false,
                first.StatusCode,
                first.Data,
                tokenResult.ErrorMessage ?? "Clinic access token is unavailable.");
        }

        return await SendJsonAsync<TRequest, TResponse>(
            method,
            path,
            body,
            apiKey: null,
            bearerToken: tokenResult.AccessToken,
            cancellationToken);
    }

    private Task<ClinicHttpResult<TResponse>> SendJsonAsync<TRequest, TResponse>(
        HttpMethod method,
        string path,
        TRequest body,
        string? apiKey,
        string? bearerToken,
        CancellationToken cancellationToken)
    {
        var content = JsonContent.Create(body, options: JsonOptions);
        return SendAsync<TResponse>(method, path, content, apiKey, bearerToken, cancellationToken);
    }

    private async Task<ClinicHttpResult<TResponse>> SendAsync<TResponse>(
        HttpMethod method,
        string path,
        HttpContent? content,
        string? apiKey,
        string? bearerToken,
        CancellationToken cancellationToken)
    {
        var client = httpClientFactory.CreateClient(HttpClientName);
        using var request = new HttpRequestMessage(method, path) { Content = content };

        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            request.Headers.TryAddWithoutValidation(ApiKeyHeaderName, apiKey);
        }

        if (!string.IsNullOrWhiteSpace(bearerToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        }

        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            return new ClinicHttpResult<TResponse>(false, 0, default, exception.Message);
        }

        using (response)
        {
            return await ReadEnvelopeAsync<TResponse>(response, cancellationToken);
        }
    }

    internal static async Task<ClinicHttpResult<TResponse>> ReadEnvelopeAsync<TResponse>(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        ClinicApiResponse<TResponse>? payload;
        try
        {
            payload = await response.Content.ReadFromJsonAsync<ClinicApiResponse<TResponse>>(JsonOptions, cancellationToken);
        }
        catch (JsonException)
        {
            return new ClinicHttpResult<TResponse>(
                false,
                (int)response.StatusCode,
                default,
                $"Clinic API returned {(int)response.StatusCode}.");
        }

        if (payload is null)
        {
            return new ClinicHttpResult<TResponse>(false, (int)response.StatusCode, default, "Clinic API returned an empty response.");
        }

        if (!response.IsSuccessStatusCode || !payload.Success)
        {
            var message = payload.Errors is { Count: > 0 }
                ? string.Join(" ", payload.Errors.Select(error => error.Message).Where(text => !string.IsNullOrWhiteSpace(text)))
                : $"Clinic API returned {(int)response.StatusCode}.";

            return new ClinicHttpResult<TResponse>(
                false,
                (int)response.StatusCode,
                payload.Data,
                string.IsNullOrWhiteSpace(message) ? "Clinic API request failed." : message);
        }

        return new ClinicHttpResult<TResponse>(true, (int)response.StatusCode, payload.Data, null);
    }
}
