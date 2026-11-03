namespace Dentrooper360SyncService.Clinic.Auth;

public interface ITenantRefreshTokenStoreFactory
{
    ICoreAuthRefreshTokenStore Create(string configDirectory);
}
