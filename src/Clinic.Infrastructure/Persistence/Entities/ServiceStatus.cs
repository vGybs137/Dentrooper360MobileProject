using Clinic.Infrastructure.Persistence.Entities.Common;

namespace Clinic.Infrastructure.Persistence.Entities;

public partial class ServiceStatus : SyncEntity
{
    public string? NameEn { get; set; }
    public string? NameAr { get; set; }
    public string? NameFr { get; set; }

    public int? Color { get; set; }


    public virtual ICollection<Service> Services { get; set; } = [];
}
