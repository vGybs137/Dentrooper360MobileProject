using Clinic.Infrastructure.Persistence.Entities.Common;

namespace Clinic.Infrastructure.Persistence.Entities;

public partial class AppointmentType : SyncEntity
{
    public string? NameEn { get; set; }
    public string? NameAr { get; set; }
    public string? NameFr { get; set; }

    public int? Color { get; set; }


    public virtual ICollection<Appointment> Appointments { get; set; } = [];
}
