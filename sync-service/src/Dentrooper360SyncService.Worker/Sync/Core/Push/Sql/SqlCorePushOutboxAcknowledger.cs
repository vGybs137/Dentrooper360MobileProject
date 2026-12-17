using System.Data;
using Dentrooper360SyncService.Worker.Data;
using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Worker.Sync.Core.Push.Sql;

public sealed class SqlCorePushOutboxAcknowledger(ICoreDatabase database) : ICorePushOutboxAcknowledger
{
    public Task<int> AcknowledgeAsync(Guid batchId, CancellationToken cancellationToken)
    {
        if (batchId == Guid.Empty)
        {
            throw new ArgumentException("Batch id is required.", nameof(batchId));
        }

        return database.ExecuteAsync(
            (connection, token) => AcknowledgeAsync(connection, batchId, token),
            cancellationToken);
    }

    internal static async Task<int> AcknowledgeAsync(
        SqlConnection connection,
        Guid batchId,
        CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand("SP_AckPushOutbox", connection)
        {
            CommandType = CommandType.StoredProcedure,
        };
        command.Parameters.Add("@BatchId", SqlDbType.UniqueIdentifier).Value = batchId;

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return 0;
        }

        return reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0));
    }
}
