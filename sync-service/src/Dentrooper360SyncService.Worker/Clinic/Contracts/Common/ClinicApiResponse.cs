namespace Dentrooper360SyncService.Worker.Clinic.Contracts.Common;

public sealed class ClinicApiResponse<T>
{
    public bool Success { get; init; }

    public T? Data { get; init; }

    public IReadOnlyList<ClinicApiError>? Errors { get; init; }
}
