namespace Dentrooper360SyncService.Worker.Clinic.Auth;

public sealed class TenantRefreshTokenStoreFactory : ITenantRefreshTokenStoreFactory
{
    public ICoreAuthRefreshTokenStore Create(string configDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(configDirectory);
        return new DpapiCoreAuthRefreshTokenStore(configDirectory);
    }

    public ICoreInstallationIdStore CreateInstallationIdStore(string configDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(configDirectory);
        return new FileCoreInstallationIdStore(configDirectory);
    }
}
