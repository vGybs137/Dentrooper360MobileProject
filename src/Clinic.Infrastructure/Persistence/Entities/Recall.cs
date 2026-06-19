using Clinic.Infrastructure.Persistence.Entities.Common;

namespace Clinic.Infrastructure.Persistence.Entities;

public partial class Recall : AuditEntity
{
    public Guid ProviderId { get; set; }
    public Guid PatientId { get; set; }

    public string? ServiceCode { get; set; }
    public string? ServiceNameEn { get; set; }
    public string? ServiceNameAr { get; set; }
    public string? ServiceNameFr { get; set; }

    public int Interval { get; set; }
    public int ReminderInterval { get; set; }
    public DateTimeOffset Date { get; set; }
    public DateTimeOffset DueDate { get; set; }

    public string? Note { get; set; }

    public bool IsActive { get; set; }


    public virtual Provider? CreatedByProvider { get; set; }
    public virtual Provider? ModifiedByProvider { get; set; }
    public virtual Patient Patient { get; set; } = null!;
    public virtual Provider Provider { get; set; } = null!;
}
