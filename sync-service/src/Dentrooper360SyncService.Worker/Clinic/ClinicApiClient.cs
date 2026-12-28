using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Dentrooper360SyncService.Worker.Clinic.Auth;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Ack;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Auth;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Common;
using Dentrooper360SyncService.Worker.Clinic.Contracts.FirstSync;
using Dentrooper360SyncService.Worker.Clinic.Contracts.PersonPhotos;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Pull;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Push;
using Dentrooper360SyncService.Worker.Tenant;

namespace Dentrooper360SyncService.Worker.Clinic;

public sealed class ClinicApiClient(
    IHttpClientFactory httpClientFactory,
    ClinicSettings settings,
    ITenantRuntimeAccessor runtimeAccessor) : IClinicApiClient, ICoreAuthApi
{
    public const string HttpClientName = "ClinicApi";
    public const string ApiKeyHeaderName = "X-Api-Key";

    /// <summary>
    /// Stays above the 120-second bulk MERGE timeout so a slow first-sync page is not abandoned while SQL is committing.
    /// </summary>
    public static readonly TimeSpan Timeout = TimeSpan.FromMinutes(3);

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
            request.CustomerId,
            cancellationToken);

    public Task<ClinicHttpResult<CorePushResponse>> PushAsync(CorePushRequest request, CancellationToken cancellationToken) =>
        SendAuthenticatedJsonAsync<CorePushRequest, CorePushResponse>(
            HttpMethod.Post,
            "api/sync/core/push",
            request,
            request.CustomerId,
            cancellationToken);

    public Task<ClinicHttpResult<CoreFirstSyncResponse>> FirstSyncAsync(
        CoreFirstSyncRequest request,
        CancellationToken cancellationToken) =>
        SendAuthenticatedJsonAsync<CoreFirstSyncRequest, CoreFirstSyncResponse>(
            HttpMethod.Post,
            "api/sync/core/first-sync",
            request,
            request.CustomerId,
            cancellationToken);

    public Task<ClinicHttpResult<PersonPhotoSyncResponse>> SyncPersonPhotosAsync(
        PersonPhotoSyncRequest request,
        CancellationToken cancellationToken) =>
        SendAuthenticatedJsonAsync<PersonPhotoSyncRequest, PersonPhotoSyncResponse>(
            HttpMethod.Post,
            "api/sync/core/person-photos",
            request,
            request.CustomerId,
            cancellationToken);

    public Task<ClinicHttpResult<CoreAckResponse>> AckAsync(CoreAckRequest request, CancellationToken cancellationToken) =>
        SendAuthenticatedJsonAsync<CoreAckRequest, CoreAckResponse>(
            HttpMethod.Post,
            "api/sync/core/ack",
            request,
            request.CustomerId,
            cancellationToken);

    public Task<ClinicHttpResult<VerifyCustomerResponse>> VerifyCustomerAsync(
        Guid customerId,
        string productId,
        string installationId,
        string? apiKey,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);
        ArgumentException.ThrowIfNullOrWhiteSpace(installationId);

        var path =
            $"api/auth/verify-customer?customerId={Uri.EscapeDataString(customerId.ToString())}" +
            $"&productId={Uri.EscapeDataString(productId)}" +
            $"&installationId={Uri.EscapeDataString(installationId)}";

        return SendAsync<VerifyCustomerResponse>(
            HttpMethod.Get,
            path,
            content: null,
            apiKey: apiKey ?? ResolveApiKey(),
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

    public Task<bool> RevokeAsync(string refreshToken, CancellationToken cancellationToken) =>
        RevokeAsync(refreshToken, clinicApiBaseUrl: null, cancellationToken);

    public async Task<bool> RevokeAsync(
        string refreshToken,
        string? clinicApiBaseUrl,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(refreshToken);

        if (!TryCreateRequestUri("api/auth/logout", clinicApiBaseUrl, out var requestUri, out _))
        {
            return false;
        }

        var client = httpClientFactory.CreateClient(HttpClientName);
        using var request = new HttpRequestMessage(HttpMethod.Post, requestUri)
        {
            Content = JsonContent.Create(new LogoutRequest { RefreshToken = refreshToken }, options: JsonOptions),
        };

        try
        {
            using var response = await client.SendAsync(request, cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException)
        {
            return false;
        }
    }

    private async Task<ClinicHttpResult<TResponse>> SendAuthenticatedJsonAsync<TRequest, TResponse>(
        HttpMethod method,
        string path,
        TRequest body,
        string? requestCustomerId,
        CancellationToken cancellationToken)
    {
        // Core JWTs are tenant-scoped; a request outside a tenant runtime has no credential to use.
        var session = runtimeAccessor.Current?.AuthSession;
        if (session is null)
        {
            return new ClinicHttpResult<TResponse>(false, 0, default, "Clinic request has no tenant authentication context.");
        }

        var tokenResult = await session.GetAccessTokenAsync(cancellationToken);
        if (!TryUseToken(tokenResult, requestCustomerId, out var accessToken, out var tokenError))
        {
            return new ClinicHttpResult<TResponse>(false, 0, default, tokenError);
        }

        var first = await SendJsonAsync<TRequest, TResponse>(
            method,
            path,
            body,
            apiKey: null,
            bearerToken: accessToken,
            cancellationToken);

        if (first.StatusCode != (int)HttpStatusCode.Unauthorized)
        {
            return first;
        }

        var renewed = await session.RenewAfterRejectionAsync(accessToken, first.ErrorCodes, cancellationToken);
        if (!TryUseToken(renewed, requestCustomerId, out var retryToken, out var renewError))
        {
            return first with { ErrorMessage = renewError ?? first.ErrorMessage };
        }

        return await SendJsonAsync<TRequest, TResponse>(
            method,
            path,
            body,
            apiKey: null,
            bearerToken: retryToken,
            cancellationToken);
    }

    private static bool TryUseToken(
        CoreAuthTokenResult tokenResult,
        string? requestCustomerId,
        out string accessToken,
        out string? error)
    {
        accessToken = string.Empty;
        if (!tokenResult.Succeeded || string.IsNullOrWhiteSpace(tokenResult.AccessToken))
        {
            error = tokenResult.ErrorMessage ?? "Clinic access token is unavailable.";
            return false;
        }

        if (!Guid.TryParse(requestCustomerId, out var customerId)
            || tokenResult.CustomerId != customerId)
        {
            error = "Clinic access token does not belong to the request customer.";
            return false;
        }

        accessToken = tokenResult.AccessToken;
        error = null;
        return true;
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
        if (!TryCreateRequestUri(path, clinicApiBaseUrl: null, out var requestUri, out var uriError))
        {
            return new ClinicHttpResult<TResponse>(false, 0, default, uriError);
        }

        var client = httpClientFactory.CreateClient(HttpClientName);
        using var request = new HttpRequestMessage(method, requestUri) { Content = content };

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

    private string? ResolveApiKey() =>
        runtimeAccessor.Current?.Clinic.ApiKey ?? settings.ApiKey;

    private string? ResolveBaseUrl() =>
        runtimeAccessor.Current?.Clinic.BaseUrl ?? settings.BaseUrl;

    private bool TryCreateRequestUri(
        string path,
        string? clinicApiBaseUrl,
        out Uri? requestUri,
        out string? error)
    {
        requestUri = null;
        error = null;

        var baseUrl = string.IsNullOrWhiteSpace(clinicApiBaseUrl)
            ? ResolveBaseUrl()
            : clinicApiBaseUrl;
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            error = "Clinic API base URL is not configured.";
            return false;
        }

        if (!Uri.TryCreate(baseUrl.TrimEnd('/') + "/", UriKind.Absolute, out var baseUri))
        {
            error = "Clinic API base URL is invalid.";
            return false;
        }

        requestUri = new Uri(baseUri, path);
        return true;
    }

    internal static async Task<ClinicHttpResult<TResponse>> ReadEnvelopeAsync<TResponse>(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var statusCode = (int)response.StatusCode;
        var serverDate = response.Headers.Date;

        ClinicApiResponse<TResponse>? payload;
        try
        {
            payload = await response.Content.ReadFromJsonAsync<ClinicApiResponse<TResponse>>(JsonOptions, cancellationToken);
        }
        catch (JsonException)
        {
            return new ClinicHttpResult<TResponse>(false, statusCode, default, $"Clinic API returned {statusCode}.")
            {
                ServerDate = serverDate,
            };
        }

        if (payload is null)
        {
            return new ClinicHttpResult<TResponse>(false, statusCode, default, "Clinic API returned an empty response.")
            {
                ServerDate = serverDate,
            };
        }

        if (!response.IsSuccessStatusCode || !payload.Success)
        {
            var message = payload.Errors is { Count: > 0 }
                ? string.Join(" ", payload.Errors.Select(error => error.Message).Where(text => !string.IsNullOrWhiteSpace(text)))
                : $"Clinic API returned {statusCode}.";

            return new ClinicHttpResult<TResponse>(
                false,
                statusCode,
                payload.Data,
                string.IsNullOrWhiteSpace(message) ? "Clinic API request failed." : message)
            {
                ErrorCodes = ErrorCodesOf(payload),
                ServerDate = serverDate,
            };
        }

        return new ClinicHttpResult<TResponse>(true, statusCode, payload.Data, null) { ServerDate = serverDate };
    }

    private static IReadOnlyList<string> ErrorCodesOf<TResponse>(ClinicApiResponse<TResponse> payload) =>
        payload.Errors is { Count: > 0 }
            ? payload.Errors
                .Select(error => error.Code)
                .Where(code => !string.IsNullOrWhiteSpace(code))
                .Select(code => code!)
                .ToArray()
            : [];
}
