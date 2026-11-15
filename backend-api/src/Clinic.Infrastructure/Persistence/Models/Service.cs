using System;
using System.Collections.Generic;

using Clinic.Domain;

namespace Clinic.Infrastructure.Persistence.Models;

public partial class Service : IAuditableEntity, IStringKeyedEntity
{
    public string Id { get; set; } = null!;

    public Guid CustomerId { get; set; }

    public string? CoreId { get; set; }

    public string ProviderId { get; set; } = null!;

    public Guid PatientId { get; set; }

    public string StatusId { get; set; } = null!;

    public string? Code { get; set; }

    public string NameEn { get; set; } = null!;

    public string? NameAr { get; set; }

    public string? NameFr { get; set; }

    public DateTimeOffset Date { get; set; }

    public string? Note { get; set; }

    public float Fee { get; set; }

    public int? Color { get; set; }

    public DateTimeOffset? PostedDate { get; set; }

    public bool IsPosted { get; set; }

    public string CreatedByProviderId { get; set; } = null!;

    public string? UpdatedByProviderId { get; set; }

    public string? DeletedByProviderId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }

    public DateTimeOffset LastSyncedAt { get; set; }

    public DateTimeOffset LastModifiedAt { get; set; }

    public virtual Provider CreatedByProvider { get; set; } = null!;

    public virtual Provider? DeletedByProvider { get; set; }

    public virtual Patient Patient { get; set; } = null!;

    public virtual Provider Provider { get; set; } = null!;

    public virtual ServiceStatus Status { get; set; } = null!;

    public virtual Provider? UpdatedByProvider { get; set; }
}
