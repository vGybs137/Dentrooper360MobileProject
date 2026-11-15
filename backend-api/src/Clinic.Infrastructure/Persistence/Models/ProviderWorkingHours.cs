using Clinic.Domain;

namespace Clinic.Infrastructure.Persistence.Models;

public partial class ProviderWorkingHours : IAuditableEntity, IStringKeyedEntity
{
    public string Id { get; set; } = null!;

    public string? CoreId { get; set; }

    public Guid CustomerId { get; set; }

    public string ProviderId { get; set; } = null!;

    /// <summary>
    /// Day of week: 0 = Sunday … 6 = Saturday (matches <see cref="System.DayOfWeek"/>).
    /// </summary>
    public byte DayOfWeek { get; set; }

    public TimeOnly StartHour { get; set; }

    public TimeOnly EndHour { get; set; }

    public string CreatedByProviderId { get; set; } = null!;

    public string? UpdatedByProviderId { get; set; }

    public string? DeletedByProviderId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }

    public DateTimeOffset LastSyncedAt { get; set; }

    public DateTimeOffset LastModifiedAt { get; set; }

    public virtual Provider Provider { get; set; } = null!;

    public virtual Provider CreatedByProvider { get; set; } = null!;

    public virtual Provider? UpdatedByProvider { get; set; }

    public virtual Provider? DeletedByProvider { get; set; }
}
