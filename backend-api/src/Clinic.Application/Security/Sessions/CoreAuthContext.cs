namespace Clinic.Application.Security.Sessions;

public sealed record CoreAuthContext(
    Guid SessionId,
    Guid CustomerId,
    string ProductId,
    string? InstallationId,
    DateTimeOffset ExpiresAt);
