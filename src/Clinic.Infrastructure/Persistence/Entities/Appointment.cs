using Clinic.Infrastructure.Persistence.Entities.Common;

namespace Clinic.Infrastructure.Persistence.Entities;

public partial class Appointment : AuditEntity
{
    public Guid ProviderId { get; set; }
    public Guid? PatientId { get; set; }
    public Guid? TypeId { get; set; }
    public Guid? LocationId { get; set; }

    public required string Subject { get; set; }
    public string? Status { get; set; }
    public string? Description { get; set; }

    public DateTimeOffset StartTime { get; set; }
    public DateTimeOffset EndTime { get; set; }

    public bool IsVisible { get; set; }


    public virtual Provider? CreatedByProvider { get; set; }
    public virtual Location Location { get; set; } = null!;
    public virtual Provider? ModifiedByProvider { get; set; }
    public virtual Patient? Patient { get; set; }
    public virtual Provider Provider { get; set; } = null!;
    public virtual AppointmentType Type { get; set; } = null!;
}
