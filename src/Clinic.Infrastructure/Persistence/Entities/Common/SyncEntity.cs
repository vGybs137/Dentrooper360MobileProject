using Clinic.Domain.Enums;

namespace Clinic.Infrastructure.Persistence.Entities.Common;

public class SyncEntity : CoreEntity
{
  public DateTimeOffset ServerChangedAt { get; set; }

  public SyncEntityOperation SyncOperation { get; set; }

  public int Version { get; set; } = 1;
}