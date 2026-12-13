namespace Clinic.Application.Security.Tokens;

public sealed class IssuedRefreshToken
{
    public required Guid TokenId { get; init; }

    public required Guid FamilyId { get; init; }

    public required string ProviderId { get; init; }

    public required Guid CustomerId { get; init; }

    public string? DeviceId { get; init; }

    public required string RawToken { get; init; }

    public required DateTimeOffset ExpiresAt { get; init; }
}
