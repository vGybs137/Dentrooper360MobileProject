namespace Dentrooper360SyncService.Clinic.Auth;

public sealed class TenantRefreshTokenStoreFactory : ITenantRefreshTokenStoreFactory
{
    public ICoreAuthRefreshTokenStore Create(string configDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(configDirectory);
        return new DpapiCoreAuthRefreshTokenStore(configDirectory);
    }
}
