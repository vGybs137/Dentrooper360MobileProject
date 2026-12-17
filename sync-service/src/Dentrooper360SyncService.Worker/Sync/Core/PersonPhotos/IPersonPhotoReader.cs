namespace Dentrooper360SyncService.Worker.Sync.Core.PersonPhotos;

public interface IPersonPhotoReader
{
    Task<IReadOnlyList<PersonPhotoCandidate>> ReadPageAsync(
        string? afterPersonId,
        int limit,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<PersonPhotoCandidate>> ReadByIdsAsync(
        IReadOnlyList<string> personIds,
        CancellationToken cancellationToken);
}
