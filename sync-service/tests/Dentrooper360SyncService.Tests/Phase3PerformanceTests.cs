using Dentrooper360SyncService.Worker.Clinic;
using Xunit;
using Dentrooper360SyncService.Worker.Licensing;
using Dentrooper360SyncService.Worker.Licensing.Validator;
using Dentrooper360SyncService.Worker.Sync;
using Dentrooper360SyncService.Worker.Sync.Common.Tables;
using Dentrooper360SyncService.Worker.Sync.Core.FirstSync.Sql;
using Dentrooper360SyncService.Sync.Orchestration;
using Dentrooper360SyncService.Sync.Scheduling;

namespace Dentrooper360SyncService.Tests;

public sealed class Phase3PerformanceTests
{
    [Fact]
    public void First_sync_keeps_the_1000_row_page_inside_the_http_timeout()
    {
        Assert.Equal(1000, SyncTableNames.CoreFirstSyncLimit);
        Assert.Equal(120, SqlCoreFirstSyncTableHandler.CommandTimeoutSeconds);
        Assert.True(
            TimeSpan.FromSeconds(SqlCoreFirstSyncTableHandler.CommandTimeoutSeconds) < ClinicApiClient.Timeout);
    }

    [Fact]
    public void Automatic_interval_is_two_minutes_and_a_quiet_success_waits_five()
    {
        Assert.Equal(TimeSpan.FromMinutes(2), MultiTenantSyncScheduler.DefaultInterval);
        Assert.Equal(TimeSpan.FromMinutes(2), SyncScheduler.DefaultInterval);
        var now = DateTimeOffset.Parse("2026-11-29T12:00:00Z");
        var quiet = Result(SyncRunStatus.Succeeded, created: 0);
        var until = SyncIdleSchedule.NextIdleUntil(quiet, now, MultiTenantSyncScheduler.IdleBackoff);

        Assert.Equal(now.AddMinutes(5), until);
        Assert.True(SyncIdleSchedule.ShouldSkipAutomaticRound(until, now.AddMinutes(4)));
        Assert.False(SyncIdleSchedule.ShouldSkipAutomaticRound(until, now.AddMinutes(5)));
        Assert.Null(SyncIdleSchedule.NextIdleUntil(Result(SyncRunStatus.Succeeded, created: 1), now, MultiTenantSyncScheduler.IdleBackoff));
        Assert.Null(SyncIdleSchedule.NextIdleUntil(Result(SyncRunStatus.Failed, created: 0), now, MultiTenantSyncScheduler.IdleBackoff));
    }

    [Fact]
    public void A_valid_license_is_cached_and_a_failure_is_not()
    {
        var cache = new LicenseResultCache();
        var now = DateTimeOffset.Parse("2026-11-29T12:00:00Z");
        var allowed = TenantEligibilityResult.Allow("clinic", "product");
        cache.Remember("clinic|db", LicenseValidationStatus.Valid, allowed, now, TimeSpan.FromMinutes(5));

        Assert.True(cache.TryGet("clinic|db", now.AddMinutes(4), out var hit));
        Assert.True(hit.CanSync);
        Assert.False(cache.TryGet("clinic|db", now.AddMinutes(5), out _));

        cache.Remember("clinic|db", LicenseValidationStatus.Valid, allowed, now, TimeSpan.FromMinutes(5));
        cache.Remember(
            "clinic|db",
            LicenseValidationStatus.Unavailable,
            TenantEligibilityResult.Deny("unavailable"),
            now,
            TimeSpan.FromMinutes(5));
        Assert.False(cache.TryGet("clinic|db", now, out _));
    }

    [Fact]
    public void Fifty_thousand_clinical_rows_stay_inside_the_push_rate_budget()
    {
        const int patients = 50_000;
        int requests = (int)Math.Ceiling(patients * 5d / SyncTableNames.CoreFirstSyncRowBudget);
        Assert.True(requests <= 600);
        Assert.Equal(1000, SyncTableNames.CoreFirstSyncLimit);
    }

    private static SyncRunResult Result(SyncRunStatus status, int created) =>
        new(status, "clinic", "branch", Guid.Empty, DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, null, created);
}
