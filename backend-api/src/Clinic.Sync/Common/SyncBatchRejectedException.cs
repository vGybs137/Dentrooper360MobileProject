namespace Clinic.Sync.Common;

/// <summary>
/// The batch was applied in memory and then rejected. The unit of work rolls the transaction back.
/// </summary>
public sealed class SyncBatchRejectedException : Exception
{
}
