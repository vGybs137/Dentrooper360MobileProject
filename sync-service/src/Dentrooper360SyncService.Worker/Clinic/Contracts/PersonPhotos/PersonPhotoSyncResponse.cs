using Dentrooper360SyncService.Worker.Clinic.Contracts.Common;

namespace Dentrooper360SyncService.Worker.Clinic.Contracts.PersonPhotos;

public sealed class PersonPhotoSyncResponse
{
    public int AppliedCount { get; init; }

    public int SkippedCount { get; init; }

    public IReadOnlyList<ClinicApiError>? Errors { get; init; }
}
