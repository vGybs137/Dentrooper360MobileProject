namespace Clinic.Application.Security.Sessions;

public sealed record ProviderAuthContext(
    Guid SessionId,
    string ProviderId,
    Guid CustomerId,
    Guid RegistrationId,
    Guid DeviceId,
    DateTimeOffset ExpiresAt,
    DateTimeOffset AbsoluteExpiresAt,
    Guid? OperatorId = null);
