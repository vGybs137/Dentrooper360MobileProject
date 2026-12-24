using Clinic.Application.Security.Sessions;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Clinic.Infrastructure.Repositories.Auth;

public sealed class DeviceSessionRepository(ClinicDbContext db) : IDeviceSessionRepository
{
    private readonly ClinicDbContext _db = db;

    public async Task<DeviceSessionRecord?> GetByIdAsync(
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        DeviceSession? session = await _db.DeviceSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == sessionId, cancellationToken);

        return session is null ? null : Map(session);
    }

    private static DeviceSessionRecord Map(DeviceSession session) =>
        new()
        {
            Id = session.Id,
            DevicePairingId = session.DevicePairingId,
            CustomerId = session.CustomerId,
            ProductId = session.ProductId,
            DeviceId = session.DeviceId,
            CreatedAt = session.CreatedAt,
            LastActivityAt = session.LastActivityAt,
            ExpiresAt = session.ExpiresAt,
            RevokedAt = session.RevokedAt,
            RevocationReason = session.RevocationReason
        };
}
