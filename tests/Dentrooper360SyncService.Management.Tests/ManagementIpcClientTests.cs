using System.Text.Json;
using Dentrooper360SyncService.Sync.ManagementIpc;
using Dentrooper360SyncService.Sync.Orchestration;
using Dentrooper360SyncService.Sync.Status;
using Xunit;

namespace Dentrooper360SyncService.Management.Tests;

public sealed class ManagementIpcClientTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    [Fact]
    public void Status_response_round_trips_through_json_protocol()
    {
        var store = new InMemorySyncStatusStore();
        store.RecordEligibility("A", canSync: false, reason: "License is not valid.");
        store.RecordResult(new SyncRunResult(
            SyncRunStatus.Failed,
            "A",
            "A",
            Guid.NewGuid(),
            DateTimeOffset.UtcNow.AddMinutes(-1),
            DateTimeOffset.UtcNow,
            "boom"));

        var response = new ManagementIpcResponse
        {
            Ok = true,
            Status = store.GetSnapshot(),
        };

        var json = JsonSerializer.Serialize(response, JsonOptions);
        var parsed = JsonSerializer.Deserialize<ManagementIpcResponse>(json, JsonOptions);

        Assert.NotNull(parsed);
        Assert.True(parsed.Ok);
        Assert.NotNull(parsed.Status);
        var tenant = Assert.Single(parsed.Status.Tenants);
        Assert.Equal("A", tenant.CustomerId);
        Assert.False(tenant.LastEligibilityCanSync);
        Assert.Equal("License is not valid.", tenant.LastEligibilityReason);
        Assert.Equal(SyncRunStatus.Failed, tenant.LastResult!.Status);
    }

    [Fact]
    public void TriggerSync_request_uses_stable_protocol_kind()
    {
        var request = new ManagementIpcRequest
        {
            Kind = ManagementIpcProtocol.KindTriggerSync,
            CustomerId = Guid.NewGuid().ToString("D"),
        };

        var json = JsonSerializer.Serialize(request, JsonOptions);
        var parsed = JsonSerializer.Deserialize<ManagementIpcRequest>(json, JsonOptions);

        Assert.NotNull(parsed);
        Assert.Equal(ManagementIpcProtocol.KindTriggerSync, parsed.Kind);
        Assert.Equal(request.CustomerId, parsed.CustomerId);
        Assert.Equal("Dentrooper360SyncService.Management", ManagementIpcProtocol.PipeName);
    }
}
