namespace Clinic.Infrastructure.Persistence.Models;

/// <summary>
/// Append-only auth security audit row. Never update or soft-delete in app code.
/// </summary>
public sealed class AuthAuditLog
{
    public Guid Id { get; set; }

    public string EventType { get; set; } = null!;

    public DateTimeOffset OccurredAt { get; set; }

    public string? ProviderId { get; set; }

    /// <summary>
    /// Authenticated or resolved operator. Distinct from <see cref="ProviderId"/>.
    /// Null when the operator cannot be resolved. No foreign key, matching other audit identifiers.
    /// </summary>
    public Guid? OperatorId { get; set; }

    public string? AccountId { get; set; }

    public Guid? CustomerId { get; set; }

    public Guid? FromCustomerId { get; set; }

    public Guid? ToCustomerId { get; set; }

    public string? DeviceId { get; set; }

    public string? SessionId { get; set; }

    public bool Succeeded { get; set; }

    public string? FailureReason { get; set; }

    public string? IpAddress { get; set; }

    /// <summary>JSON object of non-secret metadata key/value pairs.</summary>
    public string? MetadataJson { get; set; }
}
