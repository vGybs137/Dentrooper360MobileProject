using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Clinic.Application.Security.Authentication;
using Clinic.Application.Security.Options;
using Microsoft.Extensions.Options;

namespace Clinic.Infrastructure.Crm;

public sealed class CrmCustomerValidationClient(
    HttpClient httpClient,
    IOptions<CrmOptions> options) : ICrmCustomerValidationClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _httpClient = httpClient;
    private readonly CrmOptions _options = options.Value;

    public async Task<CrmCustomerValidationResult> ValidateAsync(
        string customerId,
        string productId,
        CancellationToken cancellationToken)
    {
        try
        {
            string baseUrl = _options.BaseUrl.TrimEnd('/');
            string url =
                $"{baseUrl}/api/customers/validate?CUST_ID={Uri.EscapeDataString(customerId)}&PRO_ID={Uri.EscapeDataString(productId)}";

            using HttpRequestMessage request = new(HttpMethod.Get, url);

            request.Headers.TryAddWithoutValidation(CrmOptions.PlatformApiKeyHeaderName, _options.ApiKey);

            using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);

            // A rejected platform key is a server configuration fault, not a verdict on the customer.
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                return CrmCustomerValidationResult.Unavailable();

            if (response.StatusCode == HttpStatusCode.NotFound)
                return CrmCustomerValidationResult.Invalid();

            if (!response.IsSuccessStatusCode)
                return CrmCustomerValidationResult.Unavailable();

            CrmValidateCustomerResponse? body = await response.Content
                .ReadFromJsonAsync<CrmValidateCustomerResponse>(JsonOptions, cancellationToken);

            if (body is null)
                return CrmCustomerValidationResult.Unavailable();

            bool identityMatches =
                IdsMatch(body.CustId, customerId) &&
                IdsMatch(body.ProdId, productId);

            return body.Valid && identityMatches
                ? CrmCustomerValidationResult.Valid(customerId, productId)
                : CrmCustomerValidationResult.Invalid();
        }
        catch (HttpRequestException)
        {
            return CrmCustomerValidationResult.Unavailable();
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return CrmCustomerValidationResult.Unavailable();
        }
        catch (JsonException)
        {
            return CrmCustomerValidationResult.Unavailable();
        }
    }

    private static bool IdsMatch(string? actual, string expected) =>
        string.IsNullOrWhiteSpace(actual) ||
        string.Equals(actual.Trim(), expected, StringComparison.OrdinalIgnoreCase);

    private sealed class CrmValidateCustomerResponse
    {
        [JsonPropertyName("cust_id")]
        public string? CustId { get; init; }

        [JsonPropertyName("prod_id")]
        public string? ProdId { get; init; }

        [JsonPropertyName("valid")]
        public bool Valid { get; init; }
    }
}
