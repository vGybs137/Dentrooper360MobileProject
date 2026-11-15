using Clinic.Domain.Enums;

namespace Clinic.Application.Auth.Abstractions;

public sealed class ProviderClinicMembershipRecord
{
    public required Guid Id { get; init; }

    public required Guid AccountId { get; init; }

    public required Guid CustomerId { get; init; }

    public required string ProviderId { get; init; }

    public string? ClinicDisplayName { get; init; }

    public required MobileSyncScope SyncScope { get; init; }

    public required int ScopeVersion { get; init; }

    public string? RoleName { get; init; }

    public required bool IsActive { get; init; }
}
