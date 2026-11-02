namespace Dentrooper360SyncService.Sync.Core.Pull.Tables.Patients;

public sealed record CorePullPatientRow(
    byte Operation,
    string MobileId,
    string? CoreId,
    string? PersonId,
    string? CurrencyId,
    bool? IsVip,
    DateTime? FileDate,
    string? ReferralSource,
    int? Balance);
