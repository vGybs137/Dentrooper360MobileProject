using Clinic.Application.Security.Audit;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Security.Audit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Clinic.Tests.Auth;

public sealed class EfAuthAuditServiceTests
{
    [Fact]
    public async Task RecordAsync_PersistsAppendOnlyRowWithoutSecrets()
    {
        await using ClinicDbContext db = CreateDb();
        EfAuthAuditService audit = new(db, NullLogger<EfAuthAuditService>.Instance);

        await audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = AuthAuditEventType.LoginSucceeded,
                OccurredAt = DateTimeOffset.Parse("2026-09-15T12:00:00Z"),
                ProviderId = "provider-1",
                OperatorId = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff"),
                CustomerId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                DeviceId = "22222222-2222-2222-2222-222222222222",
                Succeeded = true,
                IpAddress = "127.0.0.1",
                Metadata = new Dictionary<string, string>
                {
                    ["pair_kind"] = "first",
                    ["password"] = "should-be-stripped",
                    ["refresh_token"] = "should-be-stripped"
                }
            },
            CancellationToken.None);

        var row = Assert.Single(db.AuthAuditLogs);
        Assert.Equal(nameof(AuthAuditEventType.LoginSucceeded), row.EventType);
        Assert.True(row.Succeeded);
        Assert.Equal("provider-1", row.ProviderId);
        Assert.Equal(Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff"), row.OperatorId);
        Assert.Equal("127.0.0.1", row.IpAddress);
        Assert.Contains("pair_kind", row.MetadataJson);
        Assert.DoesNotContain("should-be-stripped", row.MetadataJson ?? string.Empty);
        Assert.DoesNotContain("password", row.MetadataJson ?? string.Empty);
    }

    private static ClinicDbContext CreateDb()
    {
        DbContextOptions<ClinicDbContext> options = new DbContextOptionsBuilder<ClinicDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new ClinicDbContext(options);
    }
}
