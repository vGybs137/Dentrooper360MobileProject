namespace Clinic.Application.Security.Authentication;

public interface IAuthOperatorRepository
{
    Task<AuthOperatorLookupResult> FindByCustomerAndUsernameAsync(
        Guid customerId,
        string username,
        CancellationToken cancellationToken);

    Task<AuthOperatorRecord?> GetByIdAsync(
        Guid customerId,
        Guid operatorId,
        CancellationToken cancellationToken);

    Task<AuthOperatorRecord?> RecordLoginFailureAsync(
        Guid customerId,
        Guid operatorId,
        DateTimeOffset failedAt,
        CancellationToken cancellationToken);

    Task RecordLoginSuccessAsync(
        Guid customerId,
        Guid operatorId,
        DateTimeOffset succeededAt,
        CancellationToken cancellationToken);
}
