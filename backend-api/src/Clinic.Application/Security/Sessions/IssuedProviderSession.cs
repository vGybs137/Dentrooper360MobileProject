namespace Clinic.Application.Security.Sessions;

public sealed class IssuedProviderSession
{
    public required Guid SessionId { get; init; }

    public required string RawToken { get; init; }

    public required DateTimeOffset ExpiresAt { get; init; }

    public required DateTimeOffset AbsoluteExpiresAt { get; init; }
}
