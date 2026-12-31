using System.Text.Json;
using Clinic.Application.Security.Audit;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Microsoft.Extensions.Logging;

namespace Clinic.Infrastructure.Security.Audit;

/// <summary>
/// Persists auth security events to <c>auth_audit_logs</c> (append-only).
/// Never logs tokens, passwords, or API keys.
/// </summary>
public sealed class EfAuthAuditService(
    ClinicDbContext db,
    ILogger<EfAuthAuditService> logger) : IAuthAuditService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false
    };

    private readonly ClinicDbContext _db = db;
    private readonly ILogger<EfAuthAuditService> _logger = logger;

    public async Task RecordAsync(AuthAuditEvent auditEvent, CancellationToken cancellationToken)
    {
        string eventType = auditEvent.EventType.ToString();

        AuthAuditLog row = new()
        {
            Id = Guid.NewGuid(),
            EventType = eventType,
            OccurredAt = auditEvent.OccurredAt,
            ProviderId = Truncate(auditEvent.ProviderId, 450),
            OperatorId = auditEvent.OperatorId,
            AccountId = Truncate(auditEvent.AccountId, 450),
            CustomerId = auditEvent.CustomerId,
            FromCustomerId = auditEvent.FromCustomerId,
            ToCustomerId = auditEvent.ToCustomerId,
            DeviceId = Truncate(auditEvent.DeviceId, 64),
            SessionId = Truncate(auditEvent.SessionId, 64),
            Succeeded = auditEvent.Succeeded,
            FailureReason = Truncate(auditEvent.FailureReason, 128),
            IpAddress = Truncate(auditEvent.IpAddress, 64),
            MetadataJson = SerializeMetadata(auditEvent.Metadata)
        };

        _db.AuthAuditLogs.Add(row);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            // Audit must not break auth flows if persistence fails.
            _logger.LogError(
                ex,
                "Failed to persist auth audit event {EventType} succeeded={Succeeded} customer={CustomerId} device={DeviceId}",
                eventType,
                auditEvent.Succeeded,
                auditEvent.CustomerId,
                auditEvent.DeviceId);
            return;
        }

        _logger.LogInformation(
            "Auth audit {EventType} succeeded={Succeeded} customer={CustomerId} operator={OperatorId} provider={ProviderId} device={DeviceId} reason={FailureReason}",
            eventType,
            auditEvent.Succeeded,
            auditEvent.CustomerId,
            auditEvent.OperatorId,
            auditEvent.ProviderId,
            auditEvent.DeviceId,
            auditEvent.FailureReason);
    }

    private static string? SerializeMetadata(IReadOnlyDictionary<string, string>? metadata)
    {
        if (metadata is null || metadata.Count == 0)
            return null;

        // Strip anything that looks secret-adjacent.
        Dictionary<string, string> safe = metadata
            .Where(pair => !LooksSensitive(pair.Key))
            .ToDictionary(pair => pair.Key, pair => Truncate(pair.Value, 256) ?? string.Empty);

        if (safe.Count == 0)
            return null;

        string json = JsonSerializer.Serialize(safe, JsonOptions);
        return Truncate(json, 2000);
    }

    private static readonly HashSet<string> AllowedMetadataKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "token_kind",
        "pair_kind",
        "product_id",
        "sync_scope",
        "scope_version",
        "role",
        "clinics_count",
        "installation_id"
    };

    private static bool LooksSensitive(string key)
    {
        string normalized = key.Trim().ToLowerInvariant();
        if (AllowedMetadataKeys.Contains(normalized))
            return false;

        return normalized.Contains("password", StringComparison.Ordinal)
            || normalized.Contains("token", StringComparison.Ordinal)
            || normalized.Contains("secret", StringComparison.Ordinal)
            || normalized.Contains("api_key", StringComparison.Ordinal)
            || normalized.Contains("apikey", StringComparison.Ordinal)
            || normalized.Contains("credential", StringComparison.Ordinal)
            || normalized.Contains("authorization", StringComparison.Ordinal)
            || normalized.Contains("hash", StringComparison.Ordinal)
            || normalized.Contains("salt", StringComparison.Ordinal);
    }

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        string trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }
}
