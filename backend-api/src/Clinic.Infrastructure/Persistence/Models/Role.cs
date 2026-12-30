namespace Clinic.Infrastructure.Persistence.Models;

/// <summary>
/// Tenant-scoped role. External Core identifier is stored in <see cref="CoreId"/>.
/// <see cref="Name"/> and <see cref="Description"/> lengths and nullability remain unverified in Core.
/// </summary>
public sealed class Role
{
    public Guid Id { get; set; }

    public Guid CustomerId { get; set; }

    /// <summary>Original Core role identifier. Unique with <see cref="CustomerId"/>.</summary>
    public string CoreId { get; set; } = null!;

    /// <summary>Optional role display name. Core type, length and nullability remain unverified.</summary>
    public string? Name { get; set; }

    /// <summary>Optional role description. Core type, length and nullability remain unverified.</summary>
    public string? Description { get; set; }

    public DateTimeOffset LastSyncedAt { get; set; }

    public DateTimeOffset LastModifiedAt { get; set; }

    public ICollection<Operator> Operators { get; set; } = [];

    public ICollection<RolePermission> RolePermissions { get; set; } = [];
}
