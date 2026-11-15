using Clinic.Application.Auth.Abstractions;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Auth;

public sealed class RefreshTokenRepository(ClinicDbContext db) : IRefreshTokenRepository
{
    private readonly ClinicDbContext _db = db;

    public async Task CreateAsync(RefreshTokenRecord token, CancellationToken cancellationToken)
    {
        _db.ProviderRefreshTokens.Add(new ProviderRefreshToken
        {
            Id = token.Id,
            CustomerId = token.CustomerId,
            ProviderId = token.ProviderId,
            TokenHash = token.TokenHash,
            FamilyId = token.FamilyId,
            DeviceId = token.DeviceId,
            ExpiresAt = token.ExpiresAt,
            CreatedAt = token.CreatedAt,
            RevokedAt = token.RevokedAt,
            ReplacedByTokenId = token.ReplacedByTokenId
        });

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<RefreshTokenRecord?> FindValidByHashAsync(
        string tokenHash,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        ProviderRefreshToken? token = await _db.ProviderRefreshTokens
            .AsNoTracking()
            .FirstOrDefaultAsync(
                item =>
                    item.TokenHash == tokenHash &&
                    item.RevokedAt == null &&
                    item.ExpiresAt > now,
                cancellationToken);

        return token is null ? null : Map(token);
    }

    public async Task<RefreshTokenRecord?> FindByHashAsync(
        string tokenHash,
        CancellationToken cancellationToken)
    {
        ProviderRefreshToken? token = await _db.ProviderRefreshTokens
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.TokenHash == tokenHash, cancellationToken);

        return token is null ? null : Map(token);
    }

    public async Task RevokeAsync(
        Guid tokenId,
        DateTimeOffset revokedAt,
        Guid? replacedByTokenId,
        CancellationToken cancellationToken)
    {
        ProviderRefreshToken? token = await _db.ProviderRefreshTokens
            .FirstOrDefaultAsync(item => item.Id == tokenId, cancellationToken);

        if (token is null || token.RevokedAt is not null)
            return;

        token.RevokedAt = revokedAt;
        token.ReplacedByTokenId = replacedByTokenId;

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task RevokeFamilyAsync(
        Guid familyId,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken)
    {
        List<ProviderRefreshToken> tokens = await _db.ProviderRefreshTokens
            .Where(item => item.FamilyId == familyId && item.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (ProviderRefreshToken token in tokens)
            token.RevokedAt = revokedAt;

        if (tokens.Count > 0)
            await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task RevokeAllForProviderAsync(
        string providerId,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken)
    {
        List<ProviderRefreshToken> tokens = await _db.ProviderRefreshTokens
            .Where(item => item.ProviderId == providerId && item.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (ProviderRefreshToken token in tokens)
            token.RevokedAt = revokedAt;

        if (tokens.Count > 0)
            await _db.SaveChangesAsync(cancellationToken);
    }

    private static RefreshTokenRecord Map(ProviderRefreshToken token) =>
        new()
        {
            Id = token.Id,
            CustomerId = token.CustomerId,
            ProviderId = token.ProviderId,
            TokenHash = token.TokenHash,
            FamilyId = token.FamilyId,
            DeviceId = token.DeviceId,
            ExpiresAt = token.ExpiresAt,
            CreatedAt = token.CreatedAt,
            RevokedAt = token.RevokedAt,
            ReplacedByTokenId = token.ReplacedByTokenId
        };
}
