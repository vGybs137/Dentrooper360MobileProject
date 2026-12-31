namespace Clinic.Application.Security.Sessions;

public sealed class OperatorSessionValidationResult
{
    public required OperatorSessionValidationStatus Status { get; init; }

    public OperatorAuthContext? Context { get; init; }

    public Guid? SessionId { get; init; }

    public Guid? OperatorId { get; init; }

    public string? ProviderId { get; init; }
}
