namespace Clinic.Infrastructure.Persistence.Entities;

public partial class DevicePairing
{
    public Guid Id { get; set; }
    public string CustomerId { get; set; } = null!;
    public string DeviceId { get; set; } = null!;

    public string Platform { get; set; } = null!;
    public string Version { get; set; } = null!;
    public string RegistrationKeyHash { get; set; } = null!;

    public DateTimeOffset? LastPairedAtUtc { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ModifiedAt { get; set; }
}
