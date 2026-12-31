namespace Clinic.Application.Security.Audit;

public sealed class AuthAuditEvent
{
    public required AuthAuditEventType EventType { get; init; }

    public required DateTimeOffset OccurredAt { get; init; }

    public string? ProviderId { get; init; }

    /// <summary>
    /// Authenticated or resolved operator. Distinct from <see cref="ProviderId"/>.
    /// Null when the operator cannot be resolved.
    /// </summary>
    public Guid? OperatorId { get; init; }

    public string? AccountId { get; init; }

    public Guid? CustomerId { get; init; }

    public Guid? FromCustomerId { get; init; }

    public Guid? ToCustomerId { get; init; }

    public string? DeviceId { get; init; }

    public string? SessionId { get; init; }

    public bool Succeeded { get; init; }

    public string? FailureReason { get; init; }

    public string? IpAddress { get; init; }

    public IReadOnlyDictionary<string, string>? Metadata { get; init; }
}
