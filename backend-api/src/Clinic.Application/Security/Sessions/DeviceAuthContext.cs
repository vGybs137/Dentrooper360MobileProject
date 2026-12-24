namespace Clinic.Application.Security.Sessions;

public sealed record DeviceAuthContext(
    Guid SessionId,
    Guid RegistrationId,
    Guid CustomerId,
    string ProductId,
    Guid DeviceId,
    DateTimeOffset ExpiresAt);
