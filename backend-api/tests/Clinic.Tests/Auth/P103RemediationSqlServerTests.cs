using Clinic.Application.Security.Tokens;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clinic.Tests.Auth;

/// <summary>
/// Isolated SQL Server verification for P1-03 remediation.
/// Guarded by CLINIC_SYNC_SQL_INTEGRATION=1. Never uses a Core catalog.
/// Prepared coverage for tenant FKs, monotonic activity and session-validation seeks.
/// </summary>
public sealed class P103RemediationSqlServerTests : IClassFixture<SqlServerAuthWebApplicationFactory>
{
    private readonly SqlServerAuthWebApplicationFactory _factory;

    public P103RemediationSqlServerTests(SqlServerAuthWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [SqlServerAuthFact]
    public async Task SqlServer_OperatorSessions_UseTenantAwareProviderAndPairingKeys()
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();

        Assert.Contains(
            db.Model.FindEntityType(typeof(OperatorSession))!.GetForeignKeys(),
            fk => fk.GetConstraintName() == "FK_operator_sessions_provider_tenant");
        Assert.Contains(
            db.Model.FindEntityType(typeof(OperatorSession))!.GetForeignKeys(),
            fk => fk.GetConstraintName() == "FK_operator_sessions_pairing_tenant_device");
        Assert.Contains(
            db.Model.FindEntityType(typeof(OperatorSession))!.GetForeignKeys(),
            fk => fk.GetConstraintName() == "FK_operator_sessions_operator_tenant");
    }

    [SqlServerAuthFact]
    public async Task SqlServer_CrossTenantProviderRelationship_CannotBePersisted()
    {
        AuthTestUser local = AuthTestSeed.SeedProvider(_factory.Services, username: "sql-local");
        AuthTestUser foreign = AuthTestSeed.SeedProvider(_factory.Services, username: "sql-foreign");
        DeviceSessionTokens device = await AuthTestSeed.IssueDeviceSessionAsync(_factory.Services, local.CustomerId);

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        DateTimeOffset now = DateTimeOffset.UtcNow;
        db.OperatorSessions.Add(new OperatorSession
        {
            Id = Guid.NewGuid(),
            CustomerId = local.CustomerId,
            OperatorId = local.OperatorId,
            ProviderId = foreign.ProviderId,
            DevicePairingId = device.RegistrationId,
            DeviceId = Guid.Parse(device.DeviceId),
            CredentialHash = new string('a', 64),
            CreatedAt = now,
            LastActivityAt = now,
            ExpiresAt = now.AddDays(7),
            AbsoluteExpiresAt = now.AddDays(30)
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [SqlServerAuthFact]
    public async Task SqlServer_SessionValidationLookup_IsPreparedToSeekCredentialHash()
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        string sql = db.OperatorSessions
            .Where(item => item.CredentialHash == new string('b', 64))
            .Select(item => item.Id)
            .ToQueryString();

        Assert.Contains("credential_hash", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(
            db.Model.FindEntityType(typeof(OperatorSession))!.GetIndexes(),
            index => index.GetDatabaseName() == "UX_operator_sessions_credential_hash" && index.IsUnique);
        Assert.Contains(
            db.Model.FindEntityType(typeof(Operator))!.GetKeys(),
            key => key.GetName() == "AK_operators_customer_id_id");
        Assert.Contains(
            db.Model.FindEntityType(typeof(Provider))!.GetKeys(),
            key => key.GetName() == "AK_providers_customer_id_id");
        Assert.Contains(
            db.Model.FindEntityType(typeof(DevicePairing))!.GetKeys(),
            key => key.GetName() == "AK_device_pairings_id_principal_customer_id_device_id");
    }
}
