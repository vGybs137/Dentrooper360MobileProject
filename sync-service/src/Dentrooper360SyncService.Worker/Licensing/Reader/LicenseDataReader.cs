using System.Data;
using Dentrooper360SyncService.Worker.Data;
using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Worker.Licensing.Reader;

public sealed class LicenseDataReader(CoreDatabase database) : ILicenseDataReader
{
    public Task<IReadOnlyList<EncryptedLicenseDataRecord>> ReadAsync(CancellationToken cancellationToken) =>
        database.ExecuteAsync(ReadAsync, cancellationToken);

    public static async Task<IReadOnlyList<EncryptedLicenseDataRecord>> ReadAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand("SP_GetLicenseData", connection)
        {
            CommandType = CommandType.StoredProcedure
        };

        var rows = new List<EncryptedLicenseDataRecord>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(new EncryptedLicenseDataRecord(
                reader.GetValue(0),
                reader.GetValue(1),
                reader.GetValue(2),
                reader.GetValue(3),
                reader.GetValue(4),
                reader.GetValue(5)
            ));
        }

        return rows;
    }
}
