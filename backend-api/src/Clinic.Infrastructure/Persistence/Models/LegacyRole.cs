using Clinic.Domain.Enums;

namespace Clinic.Infrastructure.Persistence.Models;

/// <summary>
/// Transitional generic role lookup used by current provider login and Core provider push.
/// Stored in <c>legacy_roles</c> until P2-01 / P3-01 replace this path.
/// </summary>
public sealed class LegacyRole
{
    public string Id { get; set; } = null!;

    public string Name { get; set; } = null!;

    /// <summary>Uppercase stable token returned to clients (e.g. RECEPTION).</summary>
    public string NormalizedName { get; set; } = null!;

    public MobileSyncScope SyncScope { get; set; }

    public ICollection<Provider> Providers { get; set; } = [];
}
