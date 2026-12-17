namespace Dentrooper360SyncService.Worker.Clinic;

public sealed record ClinicHttpResult<T>(bool Succeeded, int StatusCode, T? Data, string? ErrorMessage);
