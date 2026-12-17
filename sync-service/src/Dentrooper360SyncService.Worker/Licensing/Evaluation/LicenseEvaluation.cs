using Dentrooper360SyncService.Worker.Data;
using Dentrooper360SyncService.Worker.Licensing.Maintenance;
using Dentrooper360SyncService.Worker.Licensing.Reader;
using Dentrooper360SyncService.Worker.Licensing.Validator;

namespace Dentrooper360SyncService.Worker.Licensing.Evaluation;

internal sealed record LicenseFacts(
    bool LicenseValid,
    bool MaintenanceDue,
    string? CustomerId,
    string? ProductId)
{
    public LicenseValidationResult ToResult() =>
        LicenseValid && !MaintenanceDue && CustomerId is not null && ProductId is not null
            ? new LicenseValidationResult(LicenseValidationStatus.Valid, CustomerId, ProductId)
            : new LicenseValidationResult(LicenseValidationStatus.Invalid, CustomerId, ProductId);
}

internal static class LicenseEvaluation
{
    public static async Task<LicenseFacts> InspectAsync(
        IReadOnlyList<DecryptedLicenseDataRecord> rows,
        IServerDate serverDate,
        CancellationToken cancellationToken)
    {
        var licenseValid = false;
        var maintenanceDue = false;

        foreach (var row in rows)
        {
            if (IsValidLicenseFlag(row))
            {
                licenseValid = true;
            }

            if (IsMaintenanceRow(row) && await LicenseMaintenance.IsDueAsync(row, serverDate, cancellationToken))
            {
                maintenanceDue = true;
            }
        }

        var (customerId, productId) = ReadIdentity(rows);
        return new LicenseFacts(licenseValid, maintenanceDue, customerId, productId);
    }

    private static bool IsValidLicenseFlag(DecryptedLicenseDataRecord row) =>
        row.Column1 == "Is_Valide_License" && row.Column2.Equals("true", StringComparison.OrdinalIgnoreCase);

    private static bool IsMaintenanceRow(DecryptedLicenseDataRecord row) =>
        row.Column1 == "Maintenance_After";

    private static (string? CustomerId, string? ProductId) ReadIdentity(IReadOnlyList<DecryptedLicenseDataRecord> rows)
    {
        var identity = rows.FirstOrDefault(row => row.Column1 == "Identity");
        if (identity is null)
        {
            return (null, null);
        }

        var parts = identity.Column2.Split('|');
        return (parts[0], parts[1]);
    }
}
