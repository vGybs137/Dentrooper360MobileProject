using Clinic.Application.Security.Pairing;
using Clinic.Contracts.Auth;
using Clinic.Contracts.Common;
using LegacyPairing = Clinic.Application.Auth.Services.IDevicePairingService;

namespace Clinic.Application.Security.Bridging;

public sealed class LegacyDevicePairingAdapter(LegacyPairing legacy) : IDevicePairingService
{
    private readonly LegacyPairing _legacy = legacy;

    public Task<ServiceResponse<PairResponse>> PairAsync(
        PairRequest request,
        CancellationToken cancellationToken) =>
        _legacy.PairAsync(request, cancellationToken);
}
