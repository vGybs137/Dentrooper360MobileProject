using Clinic.Infrastructure.Persistence.Entities.Common;

namespace Clinic.Infrastructure.Persistence.Entities;

public partial class Role : SyncEntity
{
    public string Name { get; set; } = null!;


    public virtual ICollection<Provider> Providers { get; set; } = [];
}
