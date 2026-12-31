namespace Dentrooper360SyncService.Worker.Sync.Core.Pull.Tables.Patients;

public sealed record CorePullPatientRow(
    byte Operation,
    string OperationId,
    string MobileId,
    string? CoreId,
    string? PersonId,
    string? CurrencyId,
    bool? IsVip,
    DateTimeOffset? FileDate,
    string? ReferralSource,
    int? Balance);
