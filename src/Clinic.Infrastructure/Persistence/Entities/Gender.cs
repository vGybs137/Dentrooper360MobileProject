using Clinic.Infrastructure.Persistence.Entities.Common;

namespace Clinic.Infrastructure.Persistence.Entities;

public partial class Gender : SyncEntity
{
    public string? NameEn { get; set; }
    public string? NameAr { get; set; }
    public string? NameFr { get; set; }


    public virtual ICollection<Person> People { get; set; } = [];
}
