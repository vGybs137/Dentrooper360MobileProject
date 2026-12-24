namespace Dentrooper360SyncService.Worker.Clinic.Auth;

public enum CoreAuthFailureKind
{
    /// <summary>Network, timeout, rate limit or server failure. Credentials are kept; retry is deferred.</summary>
    Transient,

    /// <summary>The access JWT was rejected; one refresh may replace it.</summary>
    AccessTokenRejected,

    /// <summary>The Core session or refresh credential expired naturally; reprovisioning is allowed.</summary>
    Expired,

    /// <summary>Revocation, credential reuse, an unknown credential or a provisioning rejection.
    /// Automatic reprovisioning is forbidden until an operator resets the tenant.</summary>
    Terminal,

    /// <summary>Any other rejection. Fails the operation without changing credential state.</summary>
    Rejected,
}
