using Clinic.Application.Security.Authentication;
using Clinic.Application.Security.Crypto;
using Clinic.Application.Security.Sessions;
using Clinic.Application.Security.Tokens;
using Clinic.Domain.Auth;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Microsoft.Extensions.DependencyInjection;

namespace Clinic.Tests.Infrastructure;

public static class AuthTestSeed
{
    public const string Username = "ada";
    public const string Password = "secret";

    /// <summary>Core sync may send unsalted SHA-256 hex of the plaintext password.</summary>
    public const string CorePasswordSha256Hex = "2bb80d537b1da3e38bd30361aa855686bde0eacd7162fef6a25fe97bf527a25b";

    private static readonly IProviderPasswordProtector PasswordProtector = new ProviderPasswordProtector();

    public static AuthTestUser SeedProvider(
        CorePushWebApplicationFactory factory,
        bool isLocked = false,
        DateTimeOffset? lockedUntil = null,
        string roleId = ProviderRoleIds.Reception) =>
        SeedProvider(factory.Services, isLocked, lockedUntil, roleId);

    public static AuthTestUser SeedProvider(
        IServiceProvider services,
        bool isLocked = false,
        DateTimeOffset? lockedUntil = null,
        string roleId = ProviderRoleIds.Reception,
        Guid? customerId = null,
        string username = Username)
    {
        Guid resolvedCustomerId = customerId ?? Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        string providerId = $"{resolvedCustomerId:D}@{username}";
        DateTimeOffset now = services.GetRequiredService<TimeProvider>().GetUtcNow();

        using IServiceScope scope = services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();

        db.Persons.Add(new Person
        {
            Id = personId,
            CustomerId = resolvedCustomerId,
            FirstName = username == Username ? "Ada" : username,
            LastName = "Lovelace",
            EmailAddress = $"{username}@example.com",
            IsActive = true,
            CreatedAt = now,
            LastSyncedAt = now,
            LastModifiedAt = now
        });

        db.Providers.Add(new Provider
        {
            Id = providerId,
            CustomerId = resolvedCustomerId,
            PersonId = personId,
            Username = username,
            Password = PasswordProtector.NormalizeCoreSha256Hex(
                PasswordProtector.ComputeCoreSha256Hex(Password)),
            Color = 42,
            RoleId = roleId,
            LoginAttempts = 0,
            IsLocked = isLocked,
            LockedUntil = lockedUntil,
            CreatedAt = now,
            LastSyncedAt = now,
            LastModifiedAt = now
        });

        db.SaveChanges();

        return new AuthTestUser(resolvedCustomerId, providerId, personId);
    }

    /// <summary>
    /// Seeds a provider whose password is the core SHA-256 hex digest, stored unchanged.
    /// </summary>
    public static AuthTestUser SeedProviderWithRawSha256Password(CorePushWebApplicationFactory factory)
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        string providerId = $"{customerId:D}@ada";
        DateTimeOffset now = factory.Services.GetRequiredService<TimeProvider>().GetUtcNow();

        using IServiceScope scope = factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();

        db.Persons.Add(new Person
        {
            Id = personId,
            CustomerId = customerId,
            FirstName = "Ada",
            LastName = "Lovelace",
            EmailAddress = "ada@example.com",
            IsActive = true,
            CreatedAt = now,
            LastSyncedAt = now,
            LastModifiedAt = now
        });

        db.Providers.Add(new Provider
        {
            Id = providerId,
            CustomerId = customerId,
            PersonId = personId,
            Username = Username,
            Password = CorePasswordSha256Hex,
            Color = 42,
            RoleId = ProviderRoleIds.Reception,
            LoginAttempts = 0,
            IsLocked = false,
            LockedUntil = null,
            CreatedAt = now,
            LastSyncedAt = now,
            LastModifiedAt = now
        });

        db.SaveChanges();

        return new AuthTestUser(customerId, providerId, personId);
    }

    public static DevicePairingSeed SeedDevicePairing(
        CorePushWebApplicationFactory factory,
        Guid? customerId = null,
        Guid? deviceId = null,
        Guid? apiKey = null,
        int failedAttempts = 0,
        bool isLocked = false,
        DateTimeOffset? lockedUntil = null) =>
        SeedDevicePairing(
            factory.Services,
            customerId,
            deviceId,
            apiKey,
            failedAttempts,
            isLocked,
            lockedUntil);

    public static DevicePairingSeed SeedDevicePairing(
        IServiceProvider services,
        Guid? customerId = null,
        Guid? deviceId = null,
        Guid? apiKey = null,
        int failedAttempts = 0,
        bool isLocked = false,
        DateTimeOffset? lockedUntil = null,
        string productId = "dentrooper360")
    {
        Guid registrationId = Guid.NewGuid();
        Guid resolvedDeviceId = deviceId ?? Guid.NewGuid();
        Guid resolvedApiKey = apiKey ?? Guid.NewGuid();
        DateTimeOffset now = services.GetRequiredService<TimeProvider>().GetUtcNow();

        using IServiceScope scope = services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();

        db.DevicePairings.Add(new DevicePairing
        {
            Id = registrationId,
            CustomerId = customerId,
            ProductId = productId,
            DeviceId = resolvedDeviceId,
            DeviceName = "Clinic Tablet",
            Platform = "android",
            Version = "1.0.0",
            ApiKeyHash = ApiKeyHasher.Hash(resolvedApiKey.ToString()),
            RegistrationKeyHash = null,
            PairedAt = customerId is null ? null : now,
            UpdatedAt = now,
            FailedAttempts = failedAttempts,
            IsLocked = isLocked,
            LockedUntil = lockedUntil
        });

        db.SaveChanges();

        return new DevicePairingSeed(registrationId, customerId, resolvedDeviceId, resolvedApiKey);
    }

    public static async Task<DeviceSessionTokens> IssueDeviceSessionAsync(
        CorePushWebApplicationFactory factory,
        Guid customerId,
        Guid? deviceId = null,
        string productId = "dentrooper360") =>
        await IssueDeviceSessionAsync(factory.Services, customerId, deviceId, productId);

    public static async Task<DeviceSessionTokens> IssueDeviceSessionAsync(
        IServiceProvider services,
        Guid customerId,
        Guid? deviceId = null,
        string productId = "dentrooper360")
    {
        Guid resolvedDeviceId = deviceId ?? Guid.NewGuid();
        Guid registrationId = EnsurePairedRegistration(services, customerId, resolvedDeviceId, productId);

        using IServiceScope scope = services.CreateScope();
        ISessionRefreshTokenService sessions = scope.ServiceProvider.GetRequiredService<ISessionRefreshTokenService>();
        return await sessions.IssueDeviceSessionAsync(
            registrationId,
            customerId,
            productId,
            resolvedDeviceId,
            CancellationToken.None);
    }

    public static async Task<CoreSessionTokens> IssueCoreSessionAsync(
        CorePushWebApplicationFactory factory,
        Guid customerId,
        string productId = "dentrooper360",
        string? installationId = null) =>
        await IssueCoreSessionAsync(factory.Services, customerId, productId, installationId);

    public static async Task<CoreSessionTokens> IssueCoreSessionAsync(
        IServiceProvider services,
        Guid customerId,
        string productId = "dentrooper360",
        string? installationId = null)
    {
        using IServiceScope scope = services.CreateScope();
        ISessionRefreshTokenService sessions = scope.ServiceProvider.GetRequiredService<ISessionRefreshTokenService>();
        return await sessions.IssueCoreSessionAsync(
            customerId,
            productId,
            installationId,
            CancellationToken.None);
    }

    public static AuthTestUser EnsureProvider(
        IServiceProvider services,
        Guid customerId,
        string username = "sync-test-provider")
    {
        using IServiceScope scope = services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Provider? existing = db.Providers
            .FirstOrDefault(item =>
                item.CustomerId == customerId &&
                item.DeletedAt == null);

        if (existing is not null)
            return new AuthTestUser(existing.CustomerId, existing.Id, existing.PersonId);

        return SeedProvider(services, customerId: customerId, username: username);
    }

    public static async Task<(DeviceSessionTokens DeviceSession, IssuedProviderSession ProviderSession)> IssueAuthenticatedProviderAsync(
        CorePushWebApplicationFactory factory,
        Guid customerId,
        Guid? deviceId = null,
        string username = Username) =>
        await IssueAuthenticatedProviderAsync(factory.Services, customerId, deviceId, username);

    public static async Task<(DeviceSessionTokens DeviceSession, IssuedProviderSession ProviderSession)> IssueAuthenticatedProviderAsync(
        IServiceProvider services,
        Guid customerId,
        Guid? deviceId = null,
        string username = Username)
    {
        DeviceSessionTokens deviceSession = await IssueDeviceSessionAsync(services, customerId, deviceId);

        using IServiceScope scope = services.CreateScope();
        IAuthProviderRepository providers = scope.ServiceProvider.GetRequiredService<IAuthProviderRepository>();
        IProviderSessionService providerSessions = scope.ServiceProvider.GetRequiredService<IProviderSessionService>();

        AuthProviderRecord provider = await providers.GetByUsernameAsync(customerId, username, CancellationToken.None)
            ?? throw new InvalidOperationException("Seeded provider was not found.");

        IssuedProviderSession providerSession = await providerSessions.IssueAsync(
            provider.Id,
            customerId,
            deviceSession.RegistrationId,
            Guid.Parse(deviceSession.DeviceId),
            deviceSession.SessionId,
            CancellationToken.None)
            ?? throw new InvalidOperationException("Provider session issuance was refused.");

        return (deviceSession, providerSession);
    }

    private static Guid EnsurePairedRegistration(
        IServiceProvider services,
        Guid customerId,
        Guid deviceId,
        string productId)
    {
        using IServiceScope scope = services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        DevicePairing? existing = db.DevicePairings
            .FirstOrDefault(item => item.DeviceId == deviceId && item.CustomerId == customerId);

        if (existing is not null)
        {
            if (existing.PairedAt is null)
            {
                existing.PairedAt = services.GetRequiredService<TimeProvider>().GetUtcNow();
                db.SaveChanges();
            }

            return existing.Id;
        }

        return SeedDevicePairing(services, customerId, deviceId, productId: productId).RegistrationId;
    }
}

public sealed record AuthTestUser(Guid CustomerId, string ProviderId, Guid PersonId);

public sealed record DevicePairingSeed(Guid RegistrationId, Guid? CustomerId, Guid DeviceId, Guid ApiKey);
