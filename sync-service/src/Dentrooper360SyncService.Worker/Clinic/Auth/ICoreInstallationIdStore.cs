namespace Dentrooper360SyncService.Worker.Clinic.Auth;

/// <summary>
/// Stable identifier of this service installation for one tenant, sent during Core provisioning.
/// It labels the Core session; it is not a credential and proves nothing about authorization.
/// </summary>
public interface ICoreInstallationIdStore
{
    string GetOrCreate();
}
