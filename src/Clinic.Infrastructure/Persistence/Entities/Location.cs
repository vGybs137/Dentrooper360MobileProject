using Clinic.Infrastructure.Persistence.Entities.Common;

namespace Clinic.Infrastructure.Persistence.Entities;

public partial class Location : SyncEntity
{
    public string? NameEn { get; set; }
    public string? NameAr { get; set; }
    public string? NameFr { get; set; }


    public virtual ICollection<Appointment> Appointments { get; set; } = [];
    public virtual ICollection<ProviderLocation> ProviderLocations { get; set; } = [];
}
