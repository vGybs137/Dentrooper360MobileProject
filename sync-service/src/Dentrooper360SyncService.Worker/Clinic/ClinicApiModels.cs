using System.Text.Json;
using System.Text.Json.Serialization;

namespace Dentrooper360SyncService.Clinic;

public sealed class ClinicApiResponse<T>
{
    public bool Success { get; init; }

    public T? Data { get; init; }

    public IReadOnlyList<ClinicApiError>? Errors { get; init; }
}

public sealed class ClinicApiError
{
    public string? Code { get; init; }

    public string? Message { get; init; }

    public string? CoreId { get; init; }
}

public sealed class CorePullRequest
{
    [JsonPropertyName("customer_id")]
    public string? CustomerId { get; init; }

    [JsonPropertyName("tables")]
    public IReadOnlyList<string>? Tables { get; init; }

    [JsonPropertyName("limit")]
    public int? Limit { get; init; }
}

public sealed class CorePullResponse
{
    public Guid CustomerId { get; init; }

    public Guid BatchId { get; init; }

    public DateTimeOffset SyncTimestamp { get; init; }

    public Dictionary<string, SyncTableChanges> Changes { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    public int CreatedCount { get; init; }

    public int UpdatedCount { get; init; }

    public int DeletedCount { get; init; }

    public IReadOnlyList<ClinicApiError>? Errors { get; init; }
}

public sealed class SyncTableChanges
{
    [JsonPropertyName("created")]
    public List<JsonElement> Created { get; init; } = [];

    [JsonPropertyName("updated")]
    public List<JsonElement> Updated { get; init; } = [];

    [JsonPropertyName("deleted")]
    public List<JsonElement> Deleted { get; init; } = [];
}

public sealed class CorePushRequest
{
    [JsonPropertyName("customer_id")]
    public string? CustomerId { get; init; }

    [JsonPropertyName("batch_id")]
    public string? BatchId { get; init; }

    [JsonPropertyName("changes")]
    public Dictionary<string, SyncTableChanges>? Changes { get; init; }
}

public sealed class CorePushResponse
{
    public Guid CustomerId { get; init; }

    public Guid BatchId { get; init; }

    public DateTimeOffset SyncTimestamp { get; init; }

    public int CreatedCount { get; init; }

    public int UpdatedCount { get; init; }

    public int DeletedCount { get; init; }

    public IReadOnlyList<ClinicApiError>? Errors { get; init; }

    public IReadOnlyList<ClinicApiError>? Warnings { get; init; }
}

public sealed class CoreFirstSyncRequest
{
    [JsonPropertyName("customer_id")]
    public string? CustomerId { get; init; }

    [JsonPropertyName("batch_id")]
    public string? BatchId { get; init; }

    /// <summary>
    /// Flat table → records map (no created/updated/deleted wrappers).
    /// </summary>
    [JsonPropertyName("changes")]
    public Dictionary<string, List<JsonElement>>? Changes { get; init; }
}

public sealed class PersonPhotoSyncRequest
{
    [JsonPropertyName("customer_id")]
    public string? CustomerId { get; init; }

    [JsonPropertyName("batch_id")]
    public string? BatchId { get; init; }

    [JsonPropertyName("photos")]
    public List<PersonPhotoSyncItem> Photos { get; init; } = [];
}

public sealed class PersonPhotoSyncItem
{
    [JsonPropertyName("core_id")]
    public string? CoreId { get; init; }

    [JsonPropertyName("profile_photo")]
    public string? ProfilePhoto { get; init; }
}

public sealed class PersonPhotoSyncResponse
{
    public int AppliedCount { get; init; }

    public int SkippedCount { get; init; }

    public IReadOnlyList<ClinicApiError>? Errors { get; init; }
}

public sealed class CoreFirstSyncResponse
{
    public Guid CustomerId { get; init; }

    public Guid BatchId { get; init; }

    public DateTimeOffset SyncTimestamp { get; init; }

    public int CreatedCount { get; init; }

    public int UpdatedCount { get; init; }

    public IReadOnlyList<ClinicApiError>? Errors { get; init; }

    public IReadOnlyList<ClinicApiError>? Warnings { get; init; }
}

public sealed class CoreAckRequest
{
    [JsonPropertyName("customer_id")]
    public string? CustomerId { get; init; }

    [JsonPropertyName("batch_id")]
    public string? BatchId { get; init; }

    [JsonPropertyName("created")]
    public IReadOnlyList<CoreAckCreatedIdentity>? Created { get; init; }

    [JsonPropertyName("errors")]
    public IReadOnlyList<CoreAckIssue>? Errors { get; init; }

    [JsonPropertyName("conflicts")]
    public IReadOnlyList<CoreAckIssue>? Conflicts { get; init; }
}

public sealed class CoreAckResponse
{
    public Guid CustomerId { get; init; }

    public Guid BatchId { get; init; }

    public DateTimeOffset SyncTimestamp { get; init; }

    public int AckedCount { get; init; }

    public int CreatedCount { get; init; }

    public int ErrorCount { get; init; }

    public int ConflictCount { get; init; }

    public IReadOnlyList<ClinicApiError>? Errors { get; init; }

    public IReadOnlyList<ClinicApiError>? Warnings { get; init; }
}

public sealed class CoreAckCreatedIdentity
{
    [JsonPropertyName("table")]
    public string? Table { get; init; }

    [JsonPropertyName("mobile_id")]
    public string? MobileId { get; init; }

    [JsonPropertyName("core_id")]
    public string? CoreId { get; init; }
}

public sealed class CoreAckIssue
{
    [JsonPropertyName("table")]
    public string? Table { get; init; }

    [JsonPropertyName("mobile_id")]
    public string? MobileId { get; init; }

    [JsonPropertyName("core_id")]
    public string? CoreId { get; init; }

    [JsonPropertyName("code")]
    public string? Code { get; init; }

    [JsonPropertyName("message")]
    public string? Message { get; init; }

    [JsonPropertyName("core_payload")]
    public JsonElement? CorePayload { get; init; }
}

public sealed record ClinicHttpResult<T>(bool Succeeded, int StatusCode, T? Data, string? ErrorMessage);
