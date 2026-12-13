namespace Clinic.Application.Security.Clinics;

public interface IProviderClinicMembershipRepository
{
    Task<IReadOnlyList<ProviderClinicMembershipRecord>> ListForProviderAsync(
        Guid customerId,
        string providerId,
        CancellationToken cancellationToken);

    Task<ProviderClinicMembershipRecord?> GetForProviderAsync(
        Guid customerId,
        string providerId,
        CancellationToken cancellationToken);
}
