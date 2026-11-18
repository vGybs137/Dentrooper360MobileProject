using Dentrooper360SyncService.Clinic.Auth;

namespace Dentrooper360SyncService.Clinic;

public interface IClinicApiClient
{
    Task<ClinicHttpResult<CorePullResponse>> PullAsync(CorePullRequest request, CancellationToken cancellationToken);

    Task<ClinicHttpResult<CorePushResponse>> PushAsync(CorePushRequest request, CancellationToken cancellationToken);

    Task<ClinicHttpResult<CoreFirstSyncResponse>> FirstSyncAsync(
        CoreFirstSyncRequest request,
        CancellationToken cancellationToken);

    Task<ClinicHttpResult<CoreAckResponse>> AckAsync(CoreAckRequest request, CancellationToken cancellationToken);

    Task<ClinicHttpResult<VerifyCustomerResponse>> VerifyCustomerAsync(
        Guid customerId,
        string productId,
        CancellationToken cancellationToken,
        string? apiKey = null);

    Task<ClinicHttpResult<RefreshResponse>> RefreshAsync(string refreshToken, CancellationToken cancellationToken);
}
