namespace Dentrooper360SyncService.Worker.Clinic.Auth;

public interface ICoreAuthRefreshTokenStore
{
    CoreAuthPersistedRefresh? Read();

    void Write(CoreAuthPersistedRefresh value);

    void Delete();
}
