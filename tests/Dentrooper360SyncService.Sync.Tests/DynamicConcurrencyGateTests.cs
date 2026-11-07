using Dentrooper360SyncService.Sync.Scheduling;
using Xunit;

namespace Dentrooper360SyncService.Sync.Tests;

public sealed class DynamicConcurrencyGateTests
{
    [Fact]
    public async Task Honors_dynamic_limit_changes()
    {
        var limit = 1;
        var gate = new DynamicConcurrencyGate(() => limit);
        var startedSecond = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        await gate.WaitAsync(CancellationToken.None);
        var second = Task.Run(async () =>
        {
            var wait = gate.WaitAsync(CancellationToken.None);
            startedSecond.TrySetResult();
            await wait;
        });

        await startedSecond.Task.WaitAsync(TimeSpan.FromSeconds(2));
        await Task.Delay(50);
        Assert.False(second.IsCompleted);

        limit = 2;
        gate.Release();
        await second.WaitAsync(TimeSpan.FromSeconds(2));
        gate.Release();
    }
}
