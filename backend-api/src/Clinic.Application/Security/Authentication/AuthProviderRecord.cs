namespace Clinic.Application.Security.Authentication;

public sealed class AuthProviderRecord
{
    public required string Id { get; init; }

    public required Guid CustomerId { get; init; }

    public required Guid PersonId { get; init; }

    public required string Username { get; init; }

    public required string Password { get; init; }

    public int? Color { get; init; }

    public DateTimeOffset? LastSuccessfulLogin { get; init; }

    public required int LoginAttempts { get; init; }

    public required bool IsLocked { get; init; }

    public DateTimeOffset? LockedUntil { get; init; }

    public string? FirstName { get; init; }

    public string? FatherName { get; init; }

    public string? LastName { get; init; }

    public string? EmailAddress { get; init; }

    public Clinic.Domain.Enums.MobileSyncScope SyncScope { get; init; } =
        Clinic.Domain.Enums.MobileSyncScope.FullClinic;

    public int ScopeVersion { get; init; } = 1;

    /// <summary>Normalized role token (e.g. RECEPTION). Null when unresolved.</summary>
    public string? RoleName { get; init; }

    /// <summary>Cross-clinic account id from membership, when present.</summary>
    public Guid? AccountId { get; init; }

    /// <summary>True when the provider, person, or explicit clinic membership has been deactivated/deleted.</summary>
    public bool IsDeactivated { get; init; }
}
