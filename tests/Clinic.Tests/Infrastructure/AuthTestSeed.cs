using Clinic.Application.Auth.Security;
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
        DateTimeOffset? lockedUntil = null)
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
            WorkingHoursStart = new TimeOnly(8, 0),
            WorkingHoursEnd = new TimeOnly(17, 0),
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
}

public sealed record AuthTestUser(Guid CustomerId, string ProviderId, Guid PersonId);
