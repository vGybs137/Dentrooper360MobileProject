namespace Clinic.Application.Auth.Tokens;

public enum SessionRefreshStatus
{
    Unknown = 0,
    Active = 1,
    Reuse = 2
}

public sealed class SessionRefreshInspection
{
    public required SessionRefreshStatus Status { get; init; }

    /// <summary>Set when <see cref="Status"/> is <see cref="SessionRefreshStatus.Active"/>.</summary>
    public SessionRefreshIdentity? Active { get; init; }
}
