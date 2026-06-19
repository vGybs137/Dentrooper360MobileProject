namespace Clinic.Infrastructure.Persistence.Entities.Common;

public class CoreEntity
{
  public Guid Id { get; set; }

  public required string CustomerId { get; set; }

  public string? CoreId { get; set; }
}