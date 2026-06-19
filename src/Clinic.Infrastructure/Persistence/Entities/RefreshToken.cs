namespace Clinic.Infrastructure.Persistence.Entities;

public partial class RefreshToken
{
    public Guid Id { get; set; }
    public Guid ProviderId { get; set; }
    public string CustomerId { get; set; } = null!;
    public Guid? ReplacedByTokenId { get; set; }

    public string TokenHash { get; set; } = null!;

    public DateTimeOffset ExpiresAtUtc { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? RevokedAtUtc { get; set; }


    public virtual Provider Provider { get; set; } = null!;
}
