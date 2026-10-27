namespace Dentrooper360SyncService.Licensing.Reader;

public interface ILicenseDataReader
{
    Task<IReadOnlyList<EncryptedLicenseDataRecord>> ReadAsync(CancellationToken cancellationToken);
}
