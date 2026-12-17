using Clinic.Contracts.Sync.Mobile.Pull;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Mobile.Pull.Abstraction;

namespace Clinic.Sync.Mobile.Pull.Tables.Payments;

public sealed class MobilePullPaymentTableHandler(
    IMobilePullSyncTableRepository<MobilePullPaymentRecord> repository)
    : MobilePullSyncTableHandlerBase<MobilePullPaymentRecord>(repository)
{
    public override string TableName => SyncTableNames.Payments;
}
