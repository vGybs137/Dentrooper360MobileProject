namespace Dentrooper360SyncService.Data;

public interface IServerDate
{
    Task<DateTime> GetAsync(CancellationToken cancellationToken);
}
