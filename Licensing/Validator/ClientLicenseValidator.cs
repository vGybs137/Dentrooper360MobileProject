using Dentrooper360SyncService.Cryptography;
using Dentrooper360SyncService.Data;
using Dentrooper360SyncService.Licensing.Reader;
using Microsoft.Data.SqlClient;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Dentrooper360SyncService.Licensing.Validator;

public sealed class ClientLicenseValidator(
    ITripleDesCipher cipher,
    LicenseDataReader reader,
    ServerDate serverDate,
    ILogger<ClientLicenseValidator> logger) : IClientLicenseValidator
{
    private readonly ITripleDesCipher _cipher = cipher;
    private readonly LicenseDataReader _reader = reader;
    private readonly ServerDate _serverDate = serverDate;
    private readonly ILogger<ClientLicenseValidator> _logger = logger;

    public async Task<LicenseValidationResult> ValidateAsync(CancellationToken cancellationToken)
    {
        _logger.LogDebug("License validation started.");

        IReadOnlyList<LicenseData> data;
        bool licenseValid = false;
        bool maintenanceDue = false;

        try
        {
            data = await _reader.ReadAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is SqlException or TimeoutException or InvalidOperationException)
        {
            _logger.LogWarning(ex, "License data could not be read.");
            return new LicenseValidationResult(LicenseValidationStatus.Unavailable, null);
        }

        List<DecryptedLicenseData> decryptedData = DecryptLicenseData(data);

        foreach (var row in decryptedData)
        {
            if (row.Column1 == "Is_Valide_License" && row.Column2.Equals("true", StringComparison.OrdinalIgnoreCase))
            {
                licenseValid = true;
            }

            if (row.Column1 == "Maintenance_After" && await GetMaintenanceValidAsync(row, cancellationToken))
            {
                maintenanceDue = true;
            }

        }

        var identity = decryptedData.FirstOrDefault(row => row.Column1 == "Identity");
        var customerKey = identity?.Column2.Split('|')[0];

        if (licenseValid && !maintenanceDue && customerKey is not null)
        {
            _logger.LogDebug("License is valid. Returning {CustomerKey}.", customerKey);
            return new LicenseValidationResult(LicenseValidationStatus.Valid, customerKey);
        }

        _logger.LogDebug(
            "License is not valid. LicenseValid={LicenseValid}, MaintenanceDue={MaintenanceDue}, CustomerKey={CustomerKey}.",
            licenseValid,
            maintenanceDue,
            customerKey);
        return new LicenseValidationResult(LicenseValidationStatus.Invalid, customerKey);
    }

    private List<DecryptedLicenseData> DecryptLicenseData(IReadOnlyList<LicenseData> data)
    {
        var decryptedData = new List<DecryptedLicenseData>();
        for (var index = 0; index < data.Count; index++)
        {
            var item = data[index];
            decryptedData.Add(new DecryptedLicenseData(
                DecryptColumn(item.Column1),
                DecryptColumn(item.Column2),
                DecryptColumn(item.Column3),
                DecryptColumn(item.Column4),
                DecryptColumn(item.Column5),
                DecryptColumn(item.Column6)
            ));
        }

        return decryptedData;
    }

    private string DecryptColumn(object? value)
    {
        return _cipher.Decrypt(GetRowBytes(value));
    }

    private static byte[] GetRowBytes(object? value) => value switch
    {
        byte[] bytes => bytes,
        string text => Convert.FromBase64String(text),
        null => throw new InvalidOperationException("License column is missing."),
        _ => throw new InvalidOperationException($"License column type '{value.GetType().Name}' cannot be decrypted."),
    };

    private async Task<bool> GetMaintenanceValidAsync(DecryptedLicenseData row, CancellationToken cancellationToken)
    {
        var installationDateLong = Convert.ToInt64(row.Column3);
        var maintenanceAfterDays = Convert.ToInt32(row.Column2);

        var serverDate = await _serverDate.GetAsync(cancellationToken);
        var installationDate = new DateTime(installationDateLong);
        var elapsedDays = (installationDate - serverDate).TotalDays;
        var maintenanceDue = elapsedDays >= maintenanceAfterDays;

        return maintenanceDue;
    }
}
