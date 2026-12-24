namespace Dentrooper360SyncService.Worker.Clinic.Auth;

public interface ITenantRefreshTokenStoreFactory
{
    ICoreAuthRefreshTokenStore Create(string configDirectory);

    ICoreInstallationIdStore CreateInstallationIdStore(string configDirectory);
}
