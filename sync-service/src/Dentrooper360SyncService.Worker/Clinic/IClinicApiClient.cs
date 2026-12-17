using Dentrooper360SyncService.Worker.Clinic.Contracts.Ack;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Auth;
using Dentrooper360SyncService.Worker.Clinic.Contracts.FirstSync;
using Dentrooper360SyncService.Worker.Clinic.Contracts.PersonPhotos;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Pull;
using Dentrooper360SyncService.Worker.Clinic.Contracts.Push;

namespace Dentrooper360SyncService.Worker.Clinic;

public interface IClinicApiClient
{
    Task<ClinicHttpResult<CorePullResponse>> PullAsync(CorePullRequest request, CancellationToken cancellationToken);

    Task<ClinicHttpResult<CorePushResponse>> PushAsync(CorePushRequest request, CancellationToken cancellationToken);

    Task<ClinicHttpResult<CoreFirstSyncResponse>> FirstSyncAsync(
        CoreFirstSyncRequest request,
        CancellationToken cancellationToken);

    Task<ClinicHttpResult<PersonPhotoSyncResponse>> SyncPersonPhotosAsync(
        PersonPhotoSyncRequest request,
        CancellationToken cancellationToken) =>
        Task.FromResult(new ClinicHttpResult<PersonPhotoSyncResponse>(
            false,
            0,
            default,
            "Person photo sync is not implemented by this client."));

    Task<ClinicHttpResult<CoreAckResponse>> AckAsync(CoreAckRequest request, CancellationToken cancellationToken);

    Task<ClinicHttpResult<VerifyCustomerResponse>> VerifyCustomerAsync(
        Guid customerId,
        string productId,
        CancellationToken cancellationToken,
        string? apiKey = null);

    Task<ClinicHttpResult<RefreshResponse>> RefreshAsync(string refreshToken, CancellationToken cancellationToken);
}
