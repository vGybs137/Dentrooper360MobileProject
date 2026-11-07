using Dentrooper360SyncService.Sync.Status;

namespace Dentrooper360SyncService.Sync.ManagementIpc;

public static class ManagementIpcProtocol
{
    public const string PipeName = "Dentrooper360SyncService.Management";
    public const string KindGetStatus = "GetStatus";
    public const string KindTriggerSync = "TriggerSync";
    public const string KindReloadHostSettings = "ReloadHostSettings";
    public const string KindInvalidateCaches = "InvalidateCaches";
}

public sealed class ManagementIpcRequest
{
    public string Kind { get; set; } = "";

    public string? CustomerId { get; set; }

    public int? HistoryLimit { get; set; }
}

public sealed class ManagementIpcResponse
{
    public bool Ok { get; set; }

    public string? Error { get; set; }

    public string? Message { get; set; }

    public SyncStatusSnapshot? Status { get; set; }

    public int? SyncIntervalSeconds { get; set; }

    public int? MaxConcurrentTenants { get; set; }
}
