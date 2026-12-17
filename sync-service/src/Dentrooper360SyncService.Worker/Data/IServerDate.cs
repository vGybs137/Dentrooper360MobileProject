namespace Dentrooper360SyncService.Worker.Data;

public interface IServerDate
{
    Task<DateTime> GetAsync(CancellationToken cancellationToken);
}
