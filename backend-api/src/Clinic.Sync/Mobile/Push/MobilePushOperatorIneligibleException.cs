namespace Clinic.Sync.Mobile.Push;

public sealed class MobilePushOperatorIneligibleException()
    : Exception("The authenticated operator is no longer eligible to submit clinical mutations.");
