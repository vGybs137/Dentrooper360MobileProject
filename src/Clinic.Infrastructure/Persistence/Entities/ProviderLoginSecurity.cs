namespace Clinic.Infrastructure.Persistence.Entities;

public partial class ProviderLoginSecurity
{
    public Guid Id { get; set; }
    public string CustomerId { get; set; } = null!;
    public Guid ProviderId { get; set; }

    public int FailedAttempts { get; set; }

    public DateTimeOffset? LockoutUntilUtc { get; set; }
    public DateTimeOffset? LastFailedAtUtc { get; set; }


    public virtual Provider Provider { get; set; } = null!;
}
