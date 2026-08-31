using System;
using System.Collections.Generic;

using Clinic.Domain;

namespace Clinic.Infrastructure.Persistence.Models;

public partial class Patient : IAuditableEntity, IGuidKeyedEntity
{
    public Guid Id { get; set; }

    public string? CoreId { get; set; }

    public Guid CustomerId { get; set; }

    public Guid PersonId { get; set; }

    public string? CurrencyId { get; set; }

    public bool IsVip { get; set; }

    public DateTimeOffset? VipStatusDate { get; set; }

    public DateTimeOffset? FileDate { get; set; }

    public int Balance { get; set; }

    public string CreatedByProviderId { get; set; } = null!;

    public string? UpdatedByProviderId { get; set; }

    public string? DeletedByProviderId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }

    public DateTimeOffset LastSyncedAt { get; set; }

    public DateTimeOffset LastModifiedAt { get; set; }

    public virtual ICollection<Appointment> Appointments { get; set; } = [];

    public virtual Provider CreatedByProvider { get; set; } = null!;

    public virtual Currency? Currency { get; set; }

    public virtual Provider? DeletedByProvider { get; set; }

    public virtual ICollection<Payment> Payments { get; set; } = [];

    public virtual Person Person { get; set; } = null!;

    public virtual ICollection<Recall> Recalls { get; set; } = [];

    public virtual ICollection<Service> Services { get; set; } = [];

    public virtual Provider? UpdatedByProvider { get; set; }
}
