using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clinic.Tests.Auth;

/// <summary>
/// Isolated SQL Server verification for P1-03 operator sessions.
/// Guarded by CLINIC_SYNC_SQL_INTEGRATION=1. Never uses a Core catalog.
/// </summary>
public sealed class P103SqlServerAuthIntegrationTests : IClassFixture<SqlServerAuthWebApplicationFactory>
{
    private readonly SqlServerAuthWebApplicationFactory _factory;

    public P103SqlServerAuthIntegrationTests(SqlServerAuthWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [SqlServerAuthFact]
    public async Task SqlServer_MigratedSchema_UsesOperatorSessionsWithRequiredOperatorId()
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();

        Assert.True(await TableExistsAsync(db, "operator_sessions"));
        Assert.False(await TableExistsAsync(db, "provider_sessions"));

        AuthTestUser user = AuthTestSeed.SeedProvider(_factory.Services);
        var (_, issued) = await AuthTestSeed.IssueAuthenticatedProviderAsync(
            _factory.Services,
            user.CustomerId);
        OperatorSession session = await db.OperatorSessions.SingleAsync(item => item.Id == issued.SessionId);
        Assert.Equal(user.OperatorId, session.OperatorId);
        Assert.Equal(user.ProviderId, session.ProviderId);
    }

    [SqlServerAuthFact]
    public async Task SqlServer_TwoOperatorsSharingAProvider_KeepIndependentSessions()
    {
        AuthTestUser first = AuthTestSeed.SeedProvider(_factory.Services);
        Guid secondOperatorId;
        using (IServiceScope seed = _factory.Services.CreateScope())
        {
            ClinicDbContext seedDb = seed.ServiceProvider.GetRequiredService<ClinicDbContext>();
            Operator firstOperator = await seedDb.Operators.SingleAsync(item => item.Id == first.OperatorId);
            secondOperatorId = AuthTestSeed.SeedLinkedOperator(
                seedDb,
                first.CustomerId,
                first.ProviderId,
                "bea",
                firstOperator.Password,
                DateTimeOffset.UtcNow,
                coreId: "op-bea");
            await seedDb.SaveChangesAsync();
        }

        var (device, firstSession) = await AuthTestSeed.IssueAuthenticatedProviderAsync(
            _factory.Services,
            first.CustomerId);

        using IServiceScope scope = _factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Clinic.Application.Security.Sessions.IOperatorSessionService sessions =
            scope.ServiceProvider.GetRequiredService<Clinic.Application.Security.Sessions.IOperatorSessionService>();
        Operator second = await db.Operators.SingleAsync(item => item.Id == secondOperatorId);
        Clinic.Application.Security.Sessions.IssuedOperatorSession? secondSession =
            await sessions.IssueAndCompleteLoginAsync(
                first.ProviderId,
                first.CustomerId,
                device.RegistrationId,
                Guid.Parse(device.DeviceId),
                device.SessionId,
                secondOperatorId,
                second.Password,
                CancellationToken.None);
        Assert.NotNull(secondSession);

        int revoked = await sessions.RevokeByOperatorAndCustomerAsync(
            first.OperatorId,
            first.CustomerId,
            "operator_logout",
            CancellationToken.None);
        Assert.Equal(1, revoked);
        Assert.NotNull((await db.OperatorSessions.SingleAsync(item => item.Id == firstSession.SessionId)).RevokedAt);
        Assert.Null((await db.OperatorSessions.SingleAsync(item => item.Id == secondSession.SessionId)).RevokedAt);
    }

    private static async Task<bool> TableExistsAsync(ClinicDbContext db, string tableName)
    {
        await using var command = db.Database.GetDbConnection().CreateCommand();
        if (command.Connection!.State != System.Data.ConnectionState.Open)
            await db.Database.OpenConnectionAsync();

        command.CommandText = "SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = @table";
        var parameter = command.CreateParameter();
        parameter.ParameterName = "@table";
        parameter.Value = tableName;
        command.Parameters.Add(parameter);
        object? result = await command.ExecuteScalarAsync();
        return result is not null && result is not DBNull;
    }
}
