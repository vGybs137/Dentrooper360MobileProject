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

        string password = PasswordProtector.NormalizeCoreSha256Hex(
            PasswordProtector.ComputeCoreSha256Hex(Password));

        db.Providers.Add(new Provider
        {
            Id = providerId,
            CustomerId = resolvedCustomerId,
            PersonId = personId,
            Username = username,
            Password = password,
            Color = 42,
            RoleId = roleId,
            LoginAttempts = 0,
            IsLocked = false,
            LockedUntil = null,
            CreatedAt = now,
            LastSyncedAt = now,
            LastModifiedAt = now
        });

        Guid operatorId = SeedLinkedOperator(
            db,
            resolvedCustomerId,
            providerId,
            username,
            password,
            now,
            isLocked: isLocked,
            lockedUntil: lockedUntil);

        db.SaveChanges();

        return new AuthTestUser(resolvedCustomerId, providerId, personId, operatorId);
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

        Guid operatorId = SeedLinkedOperator(
            db,
            customerId,
            providerId,
            Username,
            CorePasswordSha256Hex,
            now,
            isLocked: false,
            lockedUntil: null);

        db.SaveChanges();

        return new AuthTestUser(customerId, providerId, personId, operatorId);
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
        {
            Operator? existingOperator = db.Operators.FirstOrDefault(item =>
                item.CustomerId == existing.CustomerId &&
                item.ProviderId == existing.Id);
            Guid operatorId = existingOperator?.Id ?? SeedLinkedOperator(
                db,
                existing.CustomerId,
                existing.Id,
                existing.Username,
                existing.Password,
                services.GetRequiredService<TimeProvider>().GetUtcNow(),
                isLocked: false,
                lockedUntil: null);
            if (existingOperator is null)
                db.SaveChanges();

            return new AuthTestUser(existing.CustomerId, existing.Id, existing.PersonId, operatorId);
        }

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
        IAuthOperatorRepository operators = scope.ServiceProvider.GetRequiredService<IAuthOperatorRepository>();
        IProviderSessionService providerSessions = scope.ServiceProvider.GetRequiredService<IProviderSessionService>();

        AuthOperatorLookupResult lookup = await operators.FindByCustomerAndUsernameAsync(
            customerId,
            username,
            CancellationToken.None);
        AuthOperatorRecord operatorAccount = lookup.Operator
            ?? throw new InvalidOperationException("Seeded operator was not found.");
        if (string.IsNullOrWhiteSpace(operatorAccount.ProviderId))
            throw new InvalidOperationException("Seeded operator is not linked to a provider.");

        IssuedProviderSession providerSession = await providerSessions.IssueAsync(
            operatorAccount.ProviderId,
            customerId,
            deviceSession.RegistrationId,
            Guid.Parse(deviceSession.DeviceId),
            deviceSession.SessionId,
            operatorAccount.Id,
            CancellationToken.None)
            ?? throw new InvalidOperationException("Provider session issuance was refused.");

        return (deviceSession, providerSession);
    }

    public static Guid SeedLinkedOperator(
        ClinicDbContext db,
        Guid customerId,
        string? providerId,
        string username,
        string password,
        DateTimeOffset now,
        bool isLocked = false,
        DateTimeOffset? lockedUntil = null,
        bool isActive = true,
        bool isAccountEnabled = true,
        bool coreLocked = false,
        bool hasExpiry = false,
        DateTimeOffset? expiresAt = null,
        string? coreId = null)
    {
        Guid roleId = Guid.NewGuid();
        db.Roles.Add(new Role
        {
            Id = roleId,
            CustomerId = customerId,
            CoreId = $"role-{roleId:N}"[..20],
            Name = "Synthetic operator role",
            Description = "P1-02 synthetic fixture",
            LastSyncedAt = now,
            LastModifiedAt = now
        });

        Guid operatorId = Guid.NewGuid();
        db.Operators.Add(new Operator
        {
            Id = operatorId,
            CustomerId = customerId,
            CoreId = coreId ?? $"op-{operatorId:N}"[..18],
            ProviderId = providerId,
            Username = username,
            DisplayName = username,
            Password = password,
            RoleId = roleId,
            CanManageAllLocations = false,
            CanManageProviderLocations = false,
            IsActive = isActive,
            IsAccountEnabled = isAccountEnabled,
            IsLocked = coreLocked,
            HasExpiry = hasExpiry,
            ExpiresAt = expiresAt,
            FailedLoginAttempts = isLocked ? 5 : 0,
            LockedUntil = isLocked ? lockedUntil ?? now.AddMinutes(15) : lockedUntil,
            LastSuccessfulLoginAt = null,
            LastSyncedAt = now,
            LastModifiedAt = now
        });

        return operatorId;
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

public sealed record AuthTestUser(Guid CustomerId, string ProviderId, Guid PersonId, Guid OperatorId);

public sealed record DevicePairingSeed(Guid RegistrationId, Guid? CustomerId, Guid DeviceId, Guid ApiKey);
