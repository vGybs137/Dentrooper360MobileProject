using System;
using System.Collections.Generic;

using Clinic.Domain;

namespace Clinic.Infrastructure.Persistence.Models;

public partial class Payment : IAuditableEntity, IStringKeyedEntity
{
    public string Id { get; set; } = null!;

    public Guid CustomerId { get; set; }

    public string? CoreId { get; set; }

    public string ProviderId { get; set; } = null!;

    public Guid PatientId { get; set; }

    public string TypeId { get; set; } = null!;

    public string MethodId { get; set; } = null!;

    public string CurrencyId { get; set; } = null!;

    public string StatusId { get; set; } = null!;

    public int Amount { get; set; }

    public DateTimeOffset Date { get; set; }

    public DateTimeOffset? PostedDate { get; set; }

    public string? Description { get; set; }

    public bool IsPosted { get; set; }

    public bool IsActive { get; set; }

    public string CreatedByProviderId { get; set; } = null!;

    public string? UpdatedByProviderId { get; set; }

    public string? DeletedByProviderId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }

    public DateTimeOffset LastSyncedAt { get; set; }

    public DateTimeOffset LastModifiedAt { get; set; }

    public virtual Provider CreatedByProvider { get; set; } = null!;

    public virtual Currency Currency { get; set; } = null!;

    public virtual Provider? DeletedByProvider { get; set; }

    public virtual PaymentMethod Method { get; set; } = null!;

    public virtual Patient Patient { get; set; } = null!;

    public virtual Provider Provider { get; set; } = null!;

    public virtual PaymentStatus Status { get; set; } = null!;

    public virtual PaymentType Type { get; set; } = null!;

    public virtual Provider? UpdatedByProvider { get; set; }
}
