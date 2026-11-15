using System;
using System.Collections.Generic;

using Clinic.Domain;

namespace Clinic.Infrastructure.Persistence.Models;

public partial class Currency : IAuditableEntity, IStringKeyedEntity
{
    public string Id { get; set; } = null!;

    public string? CoreId { get; set; }

    public Guid CustomerId { get; set; }

    public string Symbol { get; set; } = null!;

    public int? Decimals { get; set; }

    public string CreatedByProviderId { get; set; } = null!;

    public string? UpdatedByProviderId { get; set; }

    public string? DeletedByProviderId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }

    public DateTimeOffset LastSyncedAt { get; set; }

    public DateTimeOffset LastModifiedAt { get; set; }

    public virtual ICollection<Patient> Patients { get; set; } = [];

    public virtual ICollection<Payment> Payments { get; set; } = [];

    public virtual ICollection<CustomerDefaultCurrency> CustomerDefaultCurrencies { get; set; } = [];

    public virtual Provider CreatedByProvider { get; set; } = null!;

    public virtual Provider? UpdatedByProvider { get; set; }

    public virtual Provider? DeletedByProvider { get; set; }
}
