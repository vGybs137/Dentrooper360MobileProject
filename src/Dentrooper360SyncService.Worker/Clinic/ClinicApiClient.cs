using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Dentrooper360SyncService.Clinic;

public sealed class ClinicApiClient(IHttpClientFactory httpClientFactory) : IClinicApiClient
{
    public const string HttpClientName = "ClinicApi";

    internal static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public Task<ClinicHttpResult<CorePullResponse>> PullAsync(CorePullRequest request, CancellationToken cancellationToken) =>
        PostAsync<CorePullRequest, CorePullResponse>("api/sync/core/pull", request, cancellationToken);

    public Task<ClinicHttpResult<CoreAckResponse>> AckAsync(CoreAckRequest request, CancellationToken cancellationToken) =>
        PostAsync<CoreAckRequest, CoreAckResponse>("api/sync/core/ack", request, cancellationToken);

    private async Task<ClinicHttpResult<TResponse>> PostAsync<TRequest, TResponse>(
        string path,
        TRequest body,
        CancellationToken cancellationToken)
    {
        var client = httpClientFactory.CreateClient(HttpClientName);
        HttpResponseMessage response;
        try
        {
            response = await client.PostAsJsonAsync(path, body, JsonOptions, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            return new ClinicHttpResult<TResponse>(false, 0, default, exception.Message);
        }

        using (response)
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
}
