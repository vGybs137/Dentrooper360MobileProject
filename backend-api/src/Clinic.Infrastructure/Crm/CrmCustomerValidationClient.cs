using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Clinic.Application.Auth.Crm;
using Clinic.Application.Auth.Options;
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
            string url =
                $"api/customers/validate?CUST_ID={Uri.EscapeDataString(customerId)}&PRO_ID={Uri.EscapeDataString(productId)}";

            using HttpRequestMessage request = new(HttpMethod.Get, url);

            request.Headers.TryAddWithoutValidation(CrmOptions.ApiKeyHeaderName, _options.ApiKey);
            request.Headers.TryAddWithoutValidation(CrmOptions.AlternateApiKeyHeaderName, _options.ApiKey);

            using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);

            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                return CrmCustomerValidationResult.Invalid();

            if (response.StatusCode == HttpStatusCode.NotFound)
                return CrmCustomerValidationResult.Invalid();

            if (!response.IsSuccessStatusCode)
                return CrmCustomerValidationResult.Invalid();

            CrmValidateCustomerResponse? body = await response.Content
                .ReadFromJsonAsync<CrmValidateCustomerResponse>(JsonOptions, cancellationToken);

            if (body is null)
                return CrmCustomerValidationResult.Invalid();

            bool identityMatches =
                IdsMatch(body.CustId, customerId) &&
                IdsMatch(body.ProdId, productId);

            return body.Valid && identityMatches
                ? CrmCustomerValidationResult.Valid(customerId, productId)
                : CrmCustomerValidationResult.Invalid();
        }
        catch (HttpRequestException)
        {
            return CrmCustomerValidationResult.Invalid();
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return CrmCustomerValidationResult.Invalid();
        }
        catch (JsonException)
        {
            return CrmCustomerValidationResult.Invalid();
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
