using Clinic.Contracts.Auth;
using Clinic.Contracts.Common;

namespace Clinic.Application.Auth.Services;

public interface IDevicePairingService
{
    Task<ServiceResponse<PairResponse>> PairAsync(PairRequest request, CancellationToken cancellationToken);
}
