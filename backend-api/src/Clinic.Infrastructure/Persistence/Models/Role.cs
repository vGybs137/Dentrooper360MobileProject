namespace Clinic.Infrastructure.Persistence.Models;

/// <summary>
/// Tenant-scoped role. External Core identifier is stored in <see cref="CoreId"/>.
/// </summary>
public sealed class Role
{
    public Guid Id { get; set; }

    public Guid CustomerId { get; set; }

    /// <summary>Original Core role identifier. Unique with <see cref="CustomerId"/>.</summary>
    public string CoreId { get; set; } = null!;

    public DateTimeOffset LastSyncedAt { get; set; }

    public DateTimeOffset LastModifiedAt { get; set; }

    public ICollection<Operator> Operators { get; set; } = [];

    public ICollection<RolePermission> RolePermissions { get; set; } = [];
}
