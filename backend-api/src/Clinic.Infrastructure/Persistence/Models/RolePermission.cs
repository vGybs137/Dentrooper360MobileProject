namespace Clinic.Infrastructure.Persistence.Models;

/// <summary>
/// Tenant-scoped permission for a role. Unused by authorization until P3-01.
/// <see cref="IsAllowed"/> stores the mapped allow/deny after Core encoding is confirmed; null remains fail-closed later.
/// </summary>
public sealed class RolePermission
{
    public Guid Id { get; set; }

    public Guid CustomerId { get; set; }

    public Guid RoleId { get; set; }

    public string PermissionKey { get; set; } = null!;

    public string PermissionContext { get; set; } = null!;

    /// <summary>
    /// Mapped permission result. Core visibility encoding and conversion remain unverified.
    /// </summary>
    public bool? IsAllowed { get; set; }

    public DateTimeOffset LastSyncedAt { get; set; }

    public DateTimeOffset LastModifiedAt { get; set; }

    public Role Role { get; set; } = null!;
}
