using Clinic.Sync.Common.Tables;
using Clinic.Sync.Mobile.Pull.Abstraction;
using Clinic.Sync.Mobile.Pull.Records;

namespace Clinic.Sync.Mobile.Pull.Tables.Payments;

public sealed class MobilePullPaymentTableHandler(
    IMobilePullSyncTableRepository<MobilePullPaymentRecord> repository)
    : MobilePullSyncTableHandlerBase<MobilePullPaymentRecord>(repository)
{
    public override string TableName => SyncTableNames.Payments;
}
