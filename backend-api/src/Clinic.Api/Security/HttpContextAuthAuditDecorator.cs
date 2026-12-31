using System.Net;
using Clinic.Application.Security.Audit;
using Clinic.Infrastructure.Security.Audit;
using Microsoft.AspNetCore.Http;

namespace Clinic.Api.Security;

/// <summary>
/// Fills <see cref="AuthAuditEvent.IpAddress"/> from the current HTTP connection when omitted.
/// </summary>
public sealed class HttpContextAuthAuditDecorator(
    EfAuthAuditService inner,
    IHttpContextAccessor httpContextAccessor) : IAuthAuditService
{
    private readonly EfAuthAuditService _inner = inner;
    private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;

    public Task RecordAsync(AuthAuditEvent auditEvent, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(auditEvent.IpAddress))
            return _inner.RecordAsync(auditEvent, cancellationToken);

        // RemoteIpAddress is the client after the forwarded-header proxy check.
        // Do not read X-Forwarded-For here.
        HttpContext? httpContext = _httpContextAccessor.HttpContext;
        IPAddress? remoteIp = httpContext?.Connection.RemoteIpAddress;
        string? ip = remoteIp is null ? null : ClientRateLimitKey.Normalize(remoteIp);
        if (string.IsNullOrWhiteSpace(ip))
            return _inner.RecordAsync(auditEvent, cancellationToken);

        AuthAuditEvent enriched = new()
        {
            EventType = auditEvent.EventType,
            OccurredAt = auditEvent.OccurredAt,
            ProviderId = auditEvent.ProviderId,
            OperatorId = auditEvent.OperatorId,
            AccountId = auditEvent.AccountId,
            CustomerId = auditEvent.CustomerId,
            FromCustomerId = auditEvent.FromCustomerId,
            ToCustomerId = auditEvent.ToCustomerId,
            DeviceId = auditEvent.DeviceId,
            SessionId = auditEvent.SessionId,
            Succeeded = auditEvent.Succeeded,
            FailureReason = auditEvent.FailureReason,
            IpAddress = ip,
            Metadata = auditEvent.Metadata
        };

        return _inner.RecordAsync(enriched, cancellationToken);
    }
}
