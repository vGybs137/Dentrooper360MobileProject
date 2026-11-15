using System;
using Clinic.Domain;
using Clinic.Domain.Enums;

namespace Clinic.Infrastructure.Persistence.Models;

public partial class ProviderClinicMembership : IAuditableEntity, IGuidKeyedEntity
{
    public Guid Id { get; set; }

    public Guid AccountId { get; set; }

    public Guid CustomerId { get; set; }

    public string ProviderId { get; set; } = null!;

    public string? ClinicDisplayName { get; set; }

    public MobileSyncScope SyncScope { get; set; }

    public int ScopeVersion { get; set; }

    public bool IsActive { get; set; }

    public string? CreatedByProviderId { get; set; }

    public string? UpdatedByProviderId { get; set; }

    public string? DeletedByProviderId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }

    public DateTimeOffset LastSyncedAt { get; set; }

    public DateTimeOffset LastModifiedAt { get; set; }

    public virtual Provider Provider { get; set; } = null!;
}
