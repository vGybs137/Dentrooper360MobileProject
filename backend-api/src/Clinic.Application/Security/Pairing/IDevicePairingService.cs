using Clinic.Contracts.Auth;
using Clinic.Contracts.Common;

namespace Clinic.Application.Security.Pairing;

public interface IDevicePairingService
{
    Task<ServiceResponse<PairResponse>> PairAsync(PairRequest request, CancellationToken cancellationToken);

    Task<ServiceResponse<RecoverRegistrationResponse>> RecoverAsync(
        RecoverRegistrationRequest request,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException();
}
