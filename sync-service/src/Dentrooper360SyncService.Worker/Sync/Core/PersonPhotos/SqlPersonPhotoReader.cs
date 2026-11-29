using System.Data;
using Dentrooper360SyncService.Data;
using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Sync.Core.PersonPhotos;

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

public sealed class SqlPersonPhotoReader(ICoreDatabase database) : IPersonPhotoReader
{
    /// <summary>
    /// Shorter than <see cref="PersonPhotoSyncOrchestrator.Budget"/> so a slow read ends
    /// before the photo loop is cancelled and the next cycle starts the same page again.
    /// </summary>
    public const int CommandTimeoutSeconds = 15;
    public Task<IReadOnlyList<PersonPhotoCandidate>> ReadPageAsync(
        string? afterPersonId,
        int limit,
        CancellationToken cancellationToken) =>
        database.ExecuteAsync(
            (connection, token) => ReadAsync(connection, afterPersonId, limit, token),
            cancellationToken);

    public Task<IReadOnlyList<PersonPhotoCandidate>> ReadByIdsAsync(
        IReadOnlyList<string> personIds,
        CancellationToken cancellationToken) =>
        database.ExecuteAsync(
            (connection, token) => ReadByIdsAsync(connection, personIds, token),
            cancellationToken);

    private static async Task<IReadOnlyList<PersonPhotoCandidate>> ReadAsync(
        SqlConnection connection,
        string? afterPersonId,
        int limit,
        CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand("SP_FirstSyncPersonPhotos", connection)
        {
            CommandType = CommandType.StoredProcedure,
            CommandTimeout = CommandTimeoutSeconds,
        };
        command.Parameters.Add("@AfterKey", SqlDbType.NVarChar, 150).Value =
            string.IsNullOrWhiteSpace(afterPersonId) ? DBNull.Value : afterPersonId;
        command.Parameters.Add("@Limit", SqlDbType.Int).Value = limit;

        var photos = new List<PersonPhotoCandidate>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            string personId = reader.GetString(reader.GetOrdinal("core_id"));
            byte[] photo = (byte[])reader.GetValue(reader.GetOrdinal("photo"));
            photos.Add(new PersonPhotoCandidate(personId, photo));
        }

        return photos;
    }

    private static async Task<IReadOnlyList<PersonPhotoCandidate>> ReadByIdsAsync(
        SqlConnection connection,
        IReadOnlyList<string> personIds,
        CancellationToken cancellationToken)
    {
        var ids = personIds
            .Select(personId => personId.Trim())
            .Where(personId => int.TryParse(personId, out _))
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        if (ids.Length == 0)
            return [];

        await using var command = new SqlCommand("SP_ReadPersonPhotosByIds", connection)
        {
            CommandType = CommandType.StoredProcedure,
            CommandTimeout = CommandTimeoutSeconds,
        };
        command.Parameters.Add("@PersonIds", SqlDbType.NVarChar, -1).Value = string.Join(',', ids);

        var photos = new List<PersonPhotoCandidate>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            photos.Add(new PersonPhotoCandidate(
                reader.GetString(reader.GetOrdinal("core_id")),
                (byte[])reader.GetValue(reader.GetOrdinal("photo"))));
        }

        return photos;
    }
}
