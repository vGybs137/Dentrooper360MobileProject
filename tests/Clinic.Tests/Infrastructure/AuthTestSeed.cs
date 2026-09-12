using Clinic.Application.Auth.Security;
using Clinic.Domain.Auth;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Microsoft.Extensions.DependencyInjection;

namespace Clinic.Tests.Infrastructure;

public static class AuthTestSeed
{
    public const string Username = "ada";
    public const string Password = "secret";

    public static AuthTestUser SeedProvider(
        CorePushWebApplicationFactory factory,
        bool isLocked = false,
        DateTimeOffset? lockedUntil = null,
        string roleId = ProviderRoleIds.Reception)
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        string providerId = $"{customerId:D}@ada";
        DateTimeOffset now = DateTimeOffset.UtcNow;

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
            Password = new Sha256PasswordHasher().Hash(Password),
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

        return new AuthTestUser(customerId, providerId, personId);
    }

    public static DevicePairingSeed SeedDevicePairing(
        CorePushWebApplicationFactory factory,
        Guid? customerId = null,
        Guid? deviceId = null,
        Guid? apiKey = null,
        int failedAttempts = 0,
        bool isLocked = false,
        DateTimeOffset? lockedUntil = null)
    {
        Guid resolvedDeviceId = deviceId ?? Guid.NewGuid();
        Guid resolvedApiKey = apiKey ?? Guid.NewGuid();
        DateTimeOffset now = DateTimeOffset.UtcNow;

        using IServiceScope scope = factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();

        db.DevicePairings.Add(new DevicePairing
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            ProductId = "dentrooper360",
            DeviceId = resolvedDeviceId,
            DeviceName = "Clinic Tablet",
            Platform = "android",
            Version = "1.0.0",
            ApiKeyHash = ApiKeyHasher.Hash(resolvedApiKey.ToString()),
            PairedAt = customerId is null ? null : now,
            UpdatedAt = now,
            FailedAttempts = failedAttempts,
            IsLocked = isLocked,
            LockedUntil = lockedUntil
        });

        db.SaveChanges();

        return new DevicePairingSeed(customerId, resolvedDeviceId, resolvedApiKey);
    }
}

public sealed record AuthTestUser(Guid CustomerId, string ProviderId, Guid PersonId);

public sealed record DevicePairingSeed(Guid? CustomerId, Guid DeviceId, Guid ApiKey);
