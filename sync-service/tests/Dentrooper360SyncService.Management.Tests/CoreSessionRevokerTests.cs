using System.Net;
using System.Security.Cryptography;
using System.Text;
using Dentrooper360SyncService.Management.Configuration.Paths;
using Dentrooper360SyncService.Management.Configuration.Security;
using Xunit;

namespace Dentrooper360SyncService.Management.Tests;

public sealed class CoreSessionRevokerTests
{
    [Fact]
    public async Task TryRevokeAsync_posts_the_stored_refresh_token_and_does_not_throw_on_network_failure()
    {
        using var temp = new TempDirectory();
        var token = "rt_active_AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";
        File.WriteAllBytes(
            SyncServicePaths.ClinicRefreshTokenPath(temp.Path),
            ProtectedData.Protect(
                Encoding.UTF8.GetBytes(
                    $$"""{"format_version":2,"customer_id":"{{Guid.NewGuid():D}}","product_id":"dentrooper360","state":"active","refresh_token":"{{token}}"}"""),
                null,
                DataProtectionScope.LocalMachine));

        var handler = new RecordingHandler(HttpStatusCode.NoContent);
        Assert.True(await CoreSessionRevoker.TryRevokeAsync(
            temp.Path,
            "https://clinic.example/",
            handler: handler));
        Assert.Equal("/api/auth/logout", handler.Path);
        Assert.Contains(token, handler.Body, StringComparison.Ordinal);

        var failing = new RecordingHandler(HttpStatusCode.ServiceUnavailable);
        Assert.False(await CoreSessionRevoker.TryRevokeAsync(
            temp.Path,
            "https://clinic.example/",
            handler: failing));
        Assert.True(File.Exists(SyncServicePaths.ClinicRefreshTokenPath(temp.Path)));
    }

    private sealed class RecordingHandler(HttpStatusCode statusCode) : HttpMessageHandler
    {
        public string? Path { get; private set; }

        public string Body { get; private set; } = "";

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Path = request.RequestUri?.AbsolutePath;
            Body = request.Content is null
                ? ""
                : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(statusCode);
        }
    }
}
