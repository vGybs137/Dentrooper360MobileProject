using Clinic.Contracts.Sync.Mobile.Push;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Mobile.Push.Abstraction;
using Clinic.Sync.Mobile.Push.Records;

namespace Clinic.Sync.Mobile.Push.Tables.Payments;

public sealed class MobilePushPaymentTableHandler(
    IMobilePushSyncTableRepository<MobilePushPaymentRecord> repository)
    : MobilePushSyncTableHandlerBase<MobilePushPaymentRecord>(repository)
{
    public override string TableName => SyncTableNames.Payments;
}
