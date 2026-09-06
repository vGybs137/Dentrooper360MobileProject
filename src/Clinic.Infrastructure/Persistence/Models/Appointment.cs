using System;
using System.Collections.Generic;

using Clinic.Domain;

namespace Clinic.Infrastructure.Persistence.Models;

public partial class Appointment : IAuditableEntity, IGuidKeyedEntity
{
    public Guid Id { get; set; }

    public string? CoreId { get; set; }

    public Guid CustomerId { get; set; }

    public string ProviderId { get; set; } = null!;

    public Guid? PatientId { get; set; }

    public string? TypeId { get; set; }

    public string? LocationId { get; set; }

    public string Subject { get; set; } = null!;

    public string Status { get; set; } = null!;

    public string? Description { get; set; }

    public DateTimeOffset StartTime { get; set; }

    public DateTimeOffset EndTime { get; set; }

    public string? CreatedByProviderId { get; set; }

    public string? UpdatedByProviderId { get; set; }

    public string? DeletedByProviderId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }

    public DateTimeOffset LastSyncedAt { get; set; }

    public DateTimeOffset LastModifiedAt { get; set; }

    public virtual Provider? CreatedByProvider { get; set; }

    public virtual Provider? UpdatedByProvider { get; set; }

    public virtual Provider? DeletedByProvider { get; set; }

    public virtual Location? Location { get; set; }

    public virtual Patient? Patient { get; set; }

    public virtual ICollection<Recall> Recalls { get; set; } = [];

    public virtual Provider Provider { get; set; } = null!;

    public virtual AppointmentType? Type { get; set; }
}
