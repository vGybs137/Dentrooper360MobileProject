using Clinic.Infrastructure.Persistence.Entities.Common;

namespace Clinic.Infrastructure.Persistence.Entities;

public partial class Currency : SyncEntity
{
    public string? Symbol { get; set; }
    public int Decimals { get; set; }


    public virtual ICollection<Patient> Patients { get; set; } = [];
    public virtual ICollection<Payment> Payments { get; set; } = [];
}
