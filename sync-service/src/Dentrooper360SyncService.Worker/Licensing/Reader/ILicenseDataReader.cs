namespace Dentrooper360SyncService.Worker.Licensing.Reader;

public interface ILicenseDataReader
{
    Task<IReadOnlyList<EncryptedLicenseDataRecord>> ReadAsync(CancellationToken cancellationToken);
}
