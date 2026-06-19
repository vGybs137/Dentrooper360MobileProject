using Clinic.Infrastructure.Persistence.Entities.Common;

namespace Clinic.Infrastructure.Persistence.Entities;

public partial class Patient : AuditEntity
{
    public Guid PersonId { get; set; }
    public Guid ProviderId { get; set; }
    public Guid? CurrencyId { get; set; }

    public bool IsVip { get; set; }
    public DateTimeOffset? VipStatusDate { get; set; }


    public virtual ICollection<Appointment> Appointments { get; set; } = [];
    public virtual ICollection<Payment> Payments { get; set; } = [];
    public virtual ICollection<Recall> Recalls { get; set; } = [];
    public virtual ICollection<Service> Services { get; set; } = [];

    public virtual Currency Currency { get; set; } = null!;
    public virtual Person Person { get; set; } = null!;
    public virtual Provider Provider { get; set; } = null!;
}
