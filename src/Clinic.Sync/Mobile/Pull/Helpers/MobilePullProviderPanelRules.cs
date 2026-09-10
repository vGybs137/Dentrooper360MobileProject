using Clinic.Domain.Enums;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Mobile.Pull.Context;

namespace Clinic.Sync.Mobile.Pull.Helpers;

/// <summary>
/// ProviderPanel pull rules: reference tables and patients stay full-clinic;
/// provider-owned clinical rows are limited to the JWT provider; out-of-scope
/// incremental changes are deletes.
/// </summary>
public static class MobilePullProviderPanelRules
{
    public static bool IsProviderPanel(MobilePullSyncContext context) =>
        context.SyncScope == MobileSyncScope.ProviderPanel &&
        !string.IsNullOrWhiteSpace(context.ProviderId);

    /// <summary>
    /// True when the client already has a prior snapshot (incremental pull).
    /// First sync must not emit deletes for every other provider's rows.
    /// </summary>
    public static bool IsIncremental(MobilePullSyncContext context) =>
        context.LastPulledSince > TimeHelper.UnixEpoch;

    public static bool BelongsToProvider(MobilePullSyncContext context, string? providerId) =>
        !IsProviderPanel(context) ||
        string.Equals(providerId, context.ProviderId, StringComparison.Ordinal);

    /// <summary>
    /// For incremental ProviderPanel pulls: rows owned by another provider are
    /// treated as deletes so reassignment / prior full-clinic data is purged locally.
    /// </summary>
    public static bool ShouldEmitScopeExitDelete(MobilePullSyncContext context, string? providerId) =>
        IsProviderPanel(context) &&
        IsIncremental(context) &&
        !BelongsToProvider(context, providerId);
}
