using Clinic.Infrastructure.Persistence.Entities.Common;

namespace Clinic.Infrastructure.Persistence.Entities;

public partial class BloodType : SyncEntity
{
    public string? Name { get; set; }

    public virtual ICollection<Person> People { get; set; } = [];
}
