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

    /// <summary>
    /// Records a successful login only when the operator is still eligible and not locked.
    /// Returns <c>false</c> when the conditional update does not apply.
    /// </summary>
    Task<bool> RecordLoginSuccessAsync(
        Guid customerId,
        Guid operatorId,
        DateTimeOffset succeededAt,
        CancellationToken cancellationToken);
}
