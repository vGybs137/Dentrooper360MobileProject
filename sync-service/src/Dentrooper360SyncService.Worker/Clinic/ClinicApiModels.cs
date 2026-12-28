namespace Dentrooper360SyncService.Worker.Clinic;

public sealed record ClinicHttpResult<T>(bool Succeeded, int StatusCode, T? Data, string? ErrorMessage)
{
    /// <summary>Machine-readable <c>errors[].code</c> values from the Clinic API envelope.</summary>
    public IReadOnlyList<string> ErrorCodes { get; init; } = [];

    /// <summary>Server <c>Date</c> response header, used to measure token lifetimes on the server clock.</summary>
    public DateTimeOffset? ServerDate { get; init; }
}
