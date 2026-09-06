using System;
using System.Collections.Generic;

using Clinic.Domain;

namespace Clinic.Infrastructure.Persistence.Models;

public partial class Recall : IAuditableEntity, IStringKeyedEntity
{
    public string Id { get; set; } = null!;

    public Guid CustomerId { get; set; }

    public string? CoreId { get; set; }

    public string ProviderId { get; set; } = null!;

    public Guid PatientId { get; set; }

    public Guid? AppointmentId { get; set; }

    public string? ServiceCode { get; set; }

    public string ServiceNameEn { get; set; } = null!;

    public string? ServiceNameAr { get; set; }

    public string? ServiceNameFr { get; set; }

    public int Interval { get; set; }

    public int ReminderInterval { get; set; }

    public DateTimeOffset Date { get; set; }

    public DateTimeOffset DueDate { get; set; }

    public string? Note { get; set; }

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

    public virtual Provider? DeletedByProvider { get; set; }

    public virtual Appointment? Appointment { get; set; }

    public virtual Patient Patient { get; set; } = null!;

    public virtual Provider Provider { get; set; } = null!;

    public virtual Provider? UpdatedByProvider { get; set; }
}
