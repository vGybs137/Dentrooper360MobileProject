using System.Net;
using System.Text;
using Clinic.Application.Security.Authentication;
using Clinic.Application.Security.Options;
using Clinic.Infrastructure.Crm;
using Microsoft.Extensions.Options;
using Xunit;

namespace Clinic.Tests.Infrastructure;

public sealed class CrmCustomerValidationClientTests
{
    [Fact]
    public async Task ValidateAsync_ReadsCrmContractAndRequiresMatchingIds()
    {
        Guid customerId = Guid.NewGuid();
        StubHandler handler = new(
            HttpStatusCode.OK,
            """{"cust_id":"{{id}}","prod_id":"dentrooper360","valid":true}""".Replace("{{id}}", customerId.ToString("D")));
        CrmCustomerValidationClient client = CreateClient(handler);

        CrmCustomerValidationResult result = await client.ValidateAsync(
            customerId.ToString("D"),
            "dentrooper360",
            CancellationToken.None);

        Assert.True(result.IsValid);
        Assert.Equal("X-Platform-Api-Key", handler.LastApiKeyHeaderName);
        Assert.Equal(FakeCrmCustomerValidationClient.ApiKey, handler.LastApiKey);
        Assert.StartsWith("https://crm.dentrooper.com/api/customers/validate?", handler.LastUri, StringComparison.Ordinal);
        Assert.Contains("CUST_ID=" + customerId.ToString("D"), handler.LastUri, StringComparison.Ordinal);
        Assert.Contains("PRO_ID=dentrooper360", handler.LastUri, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ValidateAsync_TreatsValidFalseAsInvalidCustomer()
    {
        StubHandler handler = new(HttpStatusCode.OK, """{"cust_id":"x","prod_id":"y","valid":false}""");
        CrmCustomerValidationClient client = CreateClient(handler);

        CrmCustomerValidationResult result = await client.ValidateAsync(
            Guid.NewGuid().ToString("D"),
            "dentrooper360",
            CancellationToken.None);

        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task ValidateAsync_TreatsServerErrorsAsInvalid()
    {
        StubHandler handler = new(HttpStatusCode.BadGateway, "{}");
        CrmCustomerValidationClient client = CreateClient(handler);

        CrmCustomerValidationResult result = await client.ValidateAsync(
            Guid.NewGuid().ToString("D"),
            "dentrooper360",
            CancellationToken.None);

        Assert.False(result.IsValid);
    }

    private static CrmCustomerValidationClient CreateClient(StubHandler handler)
    {
        HttpClient httpClient = new(handler)
        {
            BaseAddress = new Uri("https://crm.dentrooper.com/")
        };

        return new CrmCustomerValidationClient(
            httpClient,
            Options.Create(new CrmOptions
            {
                BaseUrl = "https://crm.dentrooper.com/",
                ApiKey = FakeCrmCustomerValidationClient.ApiKey
            }));
    }

    private sealed class StubHandler(HttpStatusCode statusCode, string json) : HttpMessageHandler
    {
        public string LastUri { get; private set; } = string.Empty;

        public string? LastApiKeyHeaderName { get; private set; }

        public string? LastApiKey { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            LastUri = request.RequestUri?.ToString() ?? string.Empty;
            if (request.Headers.TryGetValues(CrmOptions.PlatformApiKeyHeaderName, out IEnumerable<string>? values))
            {
                LastApiKeyHeaderName = CrmOptions.PlatformApiKeyHeaderName;
                LastApiKey = values.FirstOrDefault();
            }

            return Task.FromResult(new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }
    }
}
