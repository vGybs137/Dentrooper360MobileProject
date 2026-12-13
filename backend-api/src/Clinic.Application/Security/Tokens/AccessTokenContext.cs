namespace Clinic.Application.Security.Tokens;

public sealed class AccessTokenContext
{
    public string? DeviceId { get; init; }

    public string? AccountId { get; init; }

    public Guid? SessionId { get; init; }
}
