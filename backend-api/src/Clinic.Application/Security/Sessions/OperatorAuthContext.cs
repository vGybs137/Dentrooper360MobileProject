namespace Clinic.Application.Security.Sessions;

/// <summary>
/// Authenticated clinical principal. Operator identity is required.
/// <see cref="ProviderId"/> is the linked clinical relationship, not the login principal.
/// </summary>
public sealed record OperatorAuthContext(
    Guid SessionId,
    Guid OperatorId,
    string ProviderId,
    Guid CustomerId,
    Guid RegistrationId,
    Guid DeviceId,
    DateTimeOffset ExpiresAt,
    DateTimeOffset AbsoluteExpiresAt);
