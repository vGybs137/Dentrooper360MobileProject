using Clinic.Domain.Enums;

namespace Clinic.Sync.Core.Push.Tables.Services;

public sealed class CorePushServiceSyncEntity
{
    public required string Id { get; set; }

    public required string CoreId { get; set; }

    public required string ProviderId { get; set; }

    public Guid PatientId { get; set; }

    public required string StatusId { get; set; }

    public string? Code { get; set; }

    public required string NameEn { get; set; }

    public string? NameAr { get; set; }

    public string? NameFr { get; set; }

    public DateTimeOffset Date { get; set; }

    public string? Note { get; set; }

    public float Fee { get; set; }

    public int? Color { get; set; }

    public DateTimeOffset? PostedDate { get; set; }

    public bool IsPosted { get; set; }

    public required SyncEntityOperation Operation { get; set; }
}
