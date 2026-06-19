using Clinic.Infrastructure.Persistence.Entities.Common;

namespace Clinic.Infrastructure.Persistence.Entities;

public partial class ProviderLocation : SyncEntity
{
    public Guid ProviderId { get; set; }
    public Guid LocationId { get; set; }

    public string? ClinicName { get; set; }


    public virtual Location Location { get; set; } = null!;
    public virtual Provider Provider { get; set; } = null!;
}
