using Clinic.Application.Security.Options;
using Clinic.Application.Security.Tokens;
using Microsoft.Extensions.Options;

namespace Clinic.Application.Security.Pairing;

public sealed class RegistrationRecoveryCredentialService : IRegistrationRecoveryCredentialService
{
    private readonly IRegistrationRecoveryCredentialRepository _repository;
    private readonly JwtOptions _jwt;
    private readonly TimeProvider _timeProvider;

    public RegistrationRecoveryCredentialService(
        IRegistrationRecoveryCredentialRepository repository,
        IOptions<JwtOptions> jwtOptions,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _jwt = jwtOptions.Value;
        _timeProvider = timeProvider;
    }

    public async Task<IssuedRegistrationRecoveryCredential> IssueForRegistrationAsync(
        Guid devicePairingId,
        Guid customerId,
        string productId,
        Guid deviceId,
        CancellationToken cancellationToken)
    {
        if (devicePairingId == Guid.Empty)
            throw new ArgumentException("DevicePairingId must not be empty.", nameof(devicePairingId));
        if (customerId == Guid.Empty)
            throw new ArgumentException("CustomerId must not be empty.", nameof(customerId));
        if (deviceId == Guid.Empty)
            throw new ArgumentException("DeviceId must not be empty.", nameof(deviceId));
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);

        DateTimeOffset now = _timeProvider.GetUtcNow();
        DateTimeOffset expiresAt = now.AddDays(_jwt.RegistrationRecoveryInactivityDays);
        Guid credentialId = Guid.NewGuid();
        Guid familyId = Guid.NewGuid();
        string rawToken = RefreshTokenGenerator.GenerateOpaqueToken();
        string credentialHash = RefreshTokenGenerator.HashToken(rawToken);

        RegistrationRecoveryCredentialRecord record = new()
        {
            Id = credentialId,
            DevicePairingId = devicePairingId,
            CustomerId = customerId,
            ProductId = productId.Trim(),
            DeviceId = deviceId,
            FamilyId = familyId,
            CredentialHash = credentialHash,
            CreatedAt = now,
            LastUsedAt = now,
            ExpiresAt = expiresAt
        };

        await _repository.ReplaceActiveForRegistrationAsync(record, now, cancellationToken);

        return new IssuedRegistrationRecoveryCredential
        {
            CredentialId = credentialId,
            FamilyId = familyId,
            RawToken = rawToken,
            ExpiresAt = expiresAt
        };
    }

    public async Task<RegistrationRecoveryRotationResult> RotateAsync(
        string rawCredential,
        CancellationToken cancellationToken)
    {
        if (!RefreshTokenGenerator.IsWellFormedOpaqueToken(rawCredential))
        {
            return new RegistrationRecoveryRotationResult
            {
                Status = RegistrationRecoveryRotationStatus.Invalid
            };
        }

        string credentialHash = RefreshTokenGenerator.HashToken(rawCredential);
        string replacementRawToken = RefreshTokenGenerator.GenerateOpaqueToken();
        string replacementHash = RefreshTokenGenerator.HashToken(replacementRawToken);
        Guid replacementId = Guid.NewGuid();
        DateTimeOffset now = _timeProvider.GetUtcNow();

        RegistrationRecoveryRotationResult rotated = await _repository.RotateByHashAsync(
            credentialHash,
            now,
            TimeSpan.FromDays(_jwt.RegistrationRecoveryInactivityDays),
            replacementId,
            replacementHash,
            cancellationToken);

        if (rotated.Status != RegistrationRecoveryRotationStatus.Rotated || rotated.Credential is null)
            return rotated;

        return new RegistrationRecoveryRotationResult
        {
            Status = RegistrationRecoveryRotationStatus.Rotated,
            DevicePairingId = rotated.DevicePairingId,
            CustomerId = rotated.CustomerId,
            ProductId = rotated.ProductId,
            DeviceId = rotated.DeviceId,
            Credential = new IssuedRegistrationRecoveryCredential
            {
                CredentialId = rotated.Credential.CredentialId,
                FamilyId = rotated.Credential.FamilyId,
                RawToken = replacementRawToken,
                ExpiresAt = rotated.Credential.ExpiresAt
            }
        };
    }

    public Task<int> RevokeByRegistrationAsync(
        Guid devicePairingId,
        string reason,
        CancellationToken cancellationToken)
    {
        if (devicePairingId == Guid.Empty)
            return Task.FromResult(0);

        return _repository.RevokeByRegistrationAsync(
            devicePairingId,
            _timeProvider.GetUtcNow(),
            reason,
            cancellationToken);
    }
}
