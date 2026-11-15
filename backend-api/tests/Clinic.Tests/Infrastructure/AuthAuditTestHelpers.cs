using Clinic.Application.Security.Audit;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clinic.Tests.Infrastructure;

public static class AuthAuditTestHelpers
{
    public static IReadOnlyList<AuthAuditLog> GetEvents(
        CorePushWebApplicationFactory factory,
        AuthAuditEventType? eventType = null)
    {
        using IServiceScope scope = factory.Services.CreateScope();
        ClinicDbContext db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();

        IQueryable<AuthAuditLog> query = db.AuthAuditLogs.AsQueryable();
        if (eventType is { } type)
        {
            string name = type.ToString();
            query = query.Where(row => row.EventType == name);
        }

        return query.OrderBy(row => row.OccurredAt).ToList();
    }

    /// <summary>
    /// Shared in-memory DB fixtures accumulate rows; assert the latest matching event.
    /// </summary>
    public static AuthAuditLog AssertLatestEvent(
        CorePushWebApplicationFactory factory,
        AuthAuditEventType eventType,
        bool succeeded)
    {
        List<AuthAuditLog> matches = GetEvents(factory, eventType)
            .Where(item => item.Succeeded == succeeded)
            .ToList();

        Assert.NotEmpty(matches);
        AuthAuditLog row = matches[^1];
        Assert.Equal(eventType.ToString(), row.EventType);
        return row;
    }
}
