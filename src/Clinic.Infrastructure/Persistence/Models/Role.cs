using Clinic.Domain.Enums;

namespace Clinic.Infrastructure.Persistence.Models;

/// <summary>
/// System role that drives mobile sync scope for a provider in a clinic.
/// Global lookup (not tenant-scoped).
/// </summary>
public sealed class Role
{
    public string Id { get; set; } = null!;

    public string Name { get; set; } = null!;

    /// <summary>Uppercase stable token returned to clients (e.g. RECEPTION).</summary>
    public string NormalizedName { get; set; } = null!;

    public MobileSyncScope SyncScope { get; set; }

    public ICollection<Provider> Providers { get; set; } = [];
}
