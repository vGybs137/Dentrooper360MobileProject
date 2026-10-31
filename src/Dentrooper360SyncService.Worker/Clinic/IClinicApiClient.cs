namespace Dentrooper360SyncService.Clinic;

public interface IClinicApiClient
{
    Task<ClinicHttpResult<CorePullResponse>> PullAsync(CorePullRequest request, CancellationToken cancellationToken);

    Task<ClinicHttpResult<CoreAckResponse>> AckAsync(CoreAckRequest request, CancellationToken cancellationToken);
}
