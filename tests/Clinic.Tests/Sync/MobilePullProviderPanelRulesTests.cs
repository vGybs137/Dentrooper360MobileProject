using Clinic.Domain.Enums;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Mobile.Pull.Context;
using Clinic.Sync.Mobile.Pull.Helpers;
using Xunit;

namespace Clinic.Tests.Sync;

public sealed class MobilePullProviderPanelRulesTests
{
    [Fact]
    public void FullClinic_NeverEmitsScopeExitDeletes()
    {
        var context = new MobilePullSyncContext
        {
            SyncScope = MobileSyncScope.FullClinic,
            ProviderId = "prov-a",
            LastPulledSince = TimeHelper.FromUnixMilliseconds(1_700_000_000_000)
        };

        Assert.False(MobilePullProviderPanelRules.IsProviderPanel(context));
        Assert.True(MobilePullProviderPanelRules.BelongsToProvider(context, "prov-b"));
        Assert.False(MobilePullProviderPanelRules.ShouldEmitScopeExitDelete(context, "prov-b"));
    }

    [Fact]
    public void ProviderPanel_FirstSync_DoesNotEmitScopeExitDeletes()
    {
        var context = new MobilePullSyncContext
        {
            SyncScope = MobileSyncScope.ProviderPanel,
            ProviderId = "prov-a",
            LastPulledSince = TimeHelper.UnixEpoch
        };

        Assert.True(MobilePullProviderPanelRules.IsProviderPanel(context));
        Assert.False(MobilePullProviderPanelRules.IsIncremental(context));
        Assert.False(MobilePullProviderPanelRules.ShouldEmitScopeExitDelete(context, "prov-b"));
        Assert.False(MobilePullProviderPanelRules.BelongsToProvider(context, "prov-b"));
    }

    [Fact]
    public void ProviderPanel_Incremental_EmitsDeleteForOtherProvider()
    {
        var context = new MobilePullSyncContext
        {
            SyncScope = MobileSyncScope.ProviderPanel,
            ProviderId = "prov-a",
            LastPulledSince = TimeHelper.FromUnixMilliseconds(1_700_000_000_000)
        };

        Assert.True(MobilePullProviderPanelRules.ShouldEmitScopeExitDelete(context, "prov-b"));
        Assert.False(MobilePullProviderPanelRules.ShouldEmitScopeExitDelete(context, "prov-a"));
    }

    [Fact]
    public void ProviderPanel_WithoutProviderId_IsNotActive()
    {
        var context = new MobilePullSyncContext
        {
            SyncScope = MobileSyncScope.ProviderPanel,
            ProviderId = null,
            LastPulledSince = TimeHelper.FromUnixMilliseconds(1_700_000_000_000)
        };

        Assert.False(MobilePullProviderPanelRules.IsProviderPanel(context));
    }
}
