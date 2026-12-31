namespace Clinic.Sync.Mobile.Push;

public sealed class MobilePushMissingAttributionException()
    : Exception("Clinical mutations require trusted operator attribution from the authenticated session.");
