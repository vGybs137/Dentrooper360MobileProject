using System.Diagnostics;
using System.IO.Pipes;
using Dentrooper360SyncService.Management.Ipc;
using Xunit;

namespace Dentrooper360SyncService.Management.Tests;

public sealed class ManagementIpcTimeoutTests
{
    [Fact]
    public async Task GetStatus_times_out_when_the_pipe_does_not_exist()
    {
        var client = new ManagementIpcClient(
            "d360-missing-" + Guid.NewGuid().ToString("N"),
            connectTimeout: TimeSpan.FromMilliseconds(300),
            operationTimeout: TimeSpan.FromSeconds(2));

        var started = Stopwatch.StartNew();
        var call = client.GetStatusAsync();
        var completed = await Task.WhenAny(call, Task.Delay(TimeSpan.FromSeconds(5)));

        Assert.Same(call, completed);
        var error = await Assert.ThrowsAsync<TimeoutException>(() => call);
        Assert.Contains("Is the service running?", error.Message);
        Assert.True(started.Elapsed < TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task GetStatus_times_out_when_the_server_accepts_and_never_responds()
    {
        var pipeName = "d360-silent-" + Guid.NewGuid().ToString("N");
        await using var server = new NamedPipeServerStream(
            pipeName,
            PipeDirection.InOut,
            maxNumberOfServerInstances: 1,
            PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous);
        var accept = server.WaitForConnectionAsync();
        var client = new ManagementIpcClient(
            pipeName,
            connectTimeout: TimeSpan.FromSeconds(2),
            operationTimeout: TimeSpan.FromSeconds(1));

        var started = Stopwatch.StartNew();
        var call = client.GetStatusAsync();
        await accept.WaitAsync(TimeSpan.FromSeconds(2));
        var completed = await Task.WhenAny(call, Task.Delay(TimeSpan.FromSeconds(5)));

        Assert.Same(call, completed);
        var error = await Assert.ThrowsAsync<TimeoutException>(() => call);
        Assert.Contains("Is the service running?", error.Message);
        Assert.True(started.Elapsed < TimeSpan.FromSeconds(5));
    }
}
