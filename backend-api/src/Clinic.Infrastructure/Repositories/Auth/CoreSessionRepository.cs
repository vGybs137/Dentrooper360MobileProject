using Clinic.Application.Security.Sessions;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Clinic.Infrastructure.Repositories.Auth;

public sealed class CoreSessionRepository(ClinicDbContext db) : ICoreSessionRepository
{
    private readonly ClinicDbContext _db = db;

    public async Task<CoreSessionRecord?> GetByIdAsync(
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        CoreSession? session = await _db.CoreSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == sessionId, cancellationToken);

        return session is null ? null : Map(session);
    }

    private static CoreSessionRecord Map(CoreSession session) =>
        new()
        {
            Id = session.Id,
            CustomerId = session.CustomerId,
            ProductId = session.ProductId,
            InstallationId = session.InstallationId,
            CreatedAt = session.CreatedAt,
            LastActivityAt = session.LastActivityAt,
            ExpiresAt = session.ExpiresAt,
            RevokedAt = session.RevokedAt,
            RevocationReason = session.RevocationReason
        };
}
