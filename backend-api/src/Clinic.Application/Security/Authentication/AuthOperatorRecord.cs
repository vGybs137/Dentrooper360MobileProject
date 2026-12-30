namespace Clinic.Application.Security.Authentication;

public sealed class AuthOperatorRecord
{
    public required Guid Id { get; init; }

    public required Guid CustomerId { get; init; }

    public required string CoreId { get; init; }

    public required string Username { get; init; }

    public required string Password { get; init; }

    public string? DisplayName { get; init; }

    public string? ProviderId { get; init; }

    public required Guid RoleId { get; init; }

    public required bool IsActive { get; init; }

    public required bool IsAccountEnabled { get; init; }

    /// <summary>Core-controlled lock. Independent of <see cref="LockedUntil"/>.</summary>
    public required bool IsLocked { get; init; }

    public required bool HasExpiry { get; init; }

    public DateTimeOffset? ExpiresAt { get; init; }

    public required int FailedLoginAttempts { get; init; }

    public DateTimeOffset? LockedUntil { get; init; }

    public DateTimeOffset? LastSuccessfulLoginAt { get; init; }

    /// <summary>True when no provider is linked or the linked provider is ineligible.</summary>
    public required bool IsProviderUnlinkedOrIneligible { get; init; }
}
