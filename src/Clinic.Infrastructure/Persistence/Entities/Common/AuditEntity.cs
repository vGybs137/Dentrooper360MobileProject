namespace Clinic.Infrastructure.Persistence.Entities.Common;

public class AuditEntity : SyncEntity
{
  public DateTimeOffset CreatedAt { get; set; }
  public Guid? CreatedByProviderId { get; set; }

  public DateTimeOffset? ModifiedAt { get; set; }
  public Guid? ModifiedByProviderId { get; set; }

  public DateTimeOffset? DeletedAt { get; set; }
  public Guid? DeletedByProviderId { get; set; }
}