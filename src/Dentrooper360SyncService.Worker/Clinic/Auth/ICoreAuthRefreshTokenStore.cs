namespace Dentrooper360SyncService.Clinic.Auth;

public interface ICoreAuthRefreshTokenStore
{
    CoreAuthPersistedRefresh? Read();

    void Write(CoreAuthPersistedRefresh value);

    void Delete();
}
