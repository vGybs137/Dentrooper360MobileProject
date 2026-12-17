namespace Clinic.Application.Security.Tokens;

public sealed class SessionRefreshInspection
{
    public required SessionRefreshStatus Status { get; init; }

    /// <summary>Set when <see cref="Status"/> is <see cref="SessionRefreshStatus.Active"/>.</summary>
    public SessionRefreshIdentity? Active { get; init; }
}
