namespace Dentrooper360SyncService.Worker.Clinic.Contracts.Common;

public sealed class ClinicApiError
{
    public string? Code { get; init; }

    public string? Message { get; init; }

    public string? CoreId { get; init; }
}
