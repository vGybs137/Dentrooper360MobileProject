namespace Clinic.Application.Security.Sessions;

public sealed class ProviderSessionValidationResult
{
    public required ProviderSessionValidationStatus Status { get; init; }

    public ProviderAuthContext? Context { get; init; }

    public Guid? SessionId { get; init; }
}
