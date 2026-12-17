using Dentrooper360SyncService.Worker.Sync;
using Xunit;

namespace Dentrooper360SyncService.Tests;

public sealed class PersistedSyncErrorTests
{
    [Fact]
    public void Timeout_text_is_not_stored()
    {
        var stored = PersistedSyncError.FromException(new TaskCanceledException("The request was canceled due to the configured HttpClient.Timeout of 100 seconds elapsing."));

        Assert.Equal(PersistedSyncError.ApiTimeout, stored);
        Assert.DoesNotContain("HttpClient", stored, StringComparison.Ordinal);
    }

    [Fact]
    public void Http_exception_text_is_not_stored()
    {
        var stored = PersistedSyncError.FromException(
            new HttpRequestException("Connection refused (http://127.0.0.1:5184)."));

        Assert.Equal(PersistedSyncError.ApiUnreachable, stored);
        Assert.DoesNotContain("127.0.0.1", stored, StringComparison.Ordinal);
    }

    [Fact]
    public void Clinical_sync_message_is_kept()
    {
        const string message = "Clinic API returned 500.";

        Assert.Equal(message, PersistedSyncError.FromMessage(message));
    }

    [Fact]
    public void Connection_string_text_is_replaced()
    {
        var stored = PersistedSyncError.FromMessage("Login failed for user 'sync' on Server=sql.example");

        Assert.Equal(PersistedSyncError.ApiUnreachable, stored);
        Assert.DoesNotContain("sql.example", stored, StringComparison.Ordinal);
    }
}
