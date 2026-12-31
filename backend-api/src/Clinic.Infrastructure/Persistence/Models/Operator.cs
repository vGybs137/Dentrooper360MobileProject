namespace Clinic.Infrastructure.Persistence.Models;

/// <summary>
/// Tenant-scoped login account.
/// Column types are backend storage choices pending Core schema evidence.
/// Semantics follow the Core source fields documented in the Core-to-mobile mapping specification.
/// </summary>
public sealed class Operator
{
    public Guid Id { get; set; }

    public Guid CustomerId { get; set; }

    /// <summary>Original Core operator identifier. Unique with <see cref="CustomerId"/>.</summary>
    public string CoreId { get; set; } = null!;

    /// <summary>
    /// Resolved internal provider in the same customer. Null when no provider is linked.
    /// </summary>
    public string? ProviderId { get; set; }

    /// <summary>
    /// Login name. Lookup uses <c>(customer_id, username)</c>. Uniqueness is not enforced until Core authentication semantics are confirmed.
    /// </summary>
    public string Username { get; set; } = null!;

    /// <summary>Optional operator display name. Core type and nullability remain unverified.</summary>
    public string? DisplayName { get; set; }

    /// <summary>Server-side credential. Never expose through API or mobile payloads.</summary>
    public string Password { get; set; } = null!;

    public Guid RoleId { get; set; }

    /// <summary>Core AllowManageAll semantics. Does not replace role permissions.</summary>
    public bool CanManageAllLocations { get; set; }

    /// <summary>Core DomainUser semantics. Does not replace role permissions.</summary>
    public bool CanManageProviderLocations { get; set; }

    /// <summary>Core Active semantics. Login requires this and <see cref="IsAccountEnabled"/>.</summary>
    public bool IsActive { get; set; }

    /// <summary>Core ActiveOperatore semantics. Login requires this and <see cref="IsActive"/>.</summary>
    public bool IsAccountEnabled { get; set; }

    /// <summary>Core Islocked semantics. Distinct from mobile-managed <see cref="LockedUntil"/>.</summary>
    public bool IsLocked { get; set; }

    /// <summary>Core HasExpirydate semantics. Expiry is enforced only when this is on.</summary>
    public bool HasExpiry { get; set; }

    /// <summary>Core ExpirydateEnd semantics. Comparison rule remains unverified.</summary>
    public DateTimeOffset? ExpiresAt { get; set; }

    /// <summary>Mobile-managed consecutive failed login count. Independent of Core <see cref="IsLocked"/>.</summary>
    public int FailedLoginAttempts { get; set; }

    /// <summary>Mobile-managed temporary lockout expiry. Independent of Core <see cref="IsLocked"/>.</summary>
    public DateTimeOffset? LockedUntil { get; set; }

    /// <summary>Instant of the latest successful operator login.</summary>
    public DateTimeOffset? LastSuccessfulLoginAt { get; set; }

    public DateTimeOffset LastSyncedAt { get; set; }

    public DateTimeOffset LastModifiedAt { get; set; }

    public Role Role { get; set; } = null!;

    public Provider? Provider { get; set; }

    public ICollection<OperatorSession> OperatorSessions { get; set; } = [];
}
