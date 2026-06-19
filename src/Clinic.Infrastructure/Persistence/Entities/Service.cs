using Clinic.Infrastructure.Persistence.Entities.Common;

namespace Clinic.Infrastructure.Persistence.Entities;

public partial class Service : AuditEntity
{
    public Guid ProviderId { get; set; }
    public Guid PatientId { get; set; }
    public Guid StatusId { get; set; }

    public required string Code { get; set; }
    public required string NameEn { get; set; }
    public string? NameAr { get; set; }
    public string? NameFr { get; set; }

    public int Fee { get; set; }

    public int? Color { get; set; }

    public bool IsPosted { get; set; }
    public DateTimeOffset? PostedDate { get; set; }
    public DateTimeOffset Date { get; set; }


    public virtual Provider? CreatedByProvider { get; set; }
    public virtual Provider? ModifiedByProvider { get; set; }
    public virtual Patient Patient { get; set; } = null!;
    public virtual Provider Provider { get; set; } = null!;
    public virtual ServiceStatus Status { get; set; } = null!;
}
