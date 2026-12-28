namespace Dentrooper360SyncService.Worker.Clinic.Auth;

public sealed record CoreAuthSessionResult(bool Succeeded, string? ErrorMessage)
{
    public static CoreAuthSessionResult Success() => new(true, null);

    public static CoreAuthSessionResult Failure(string errorMessage) =>
        new(false, string.IsNullOrWhiteSpace(errorMessage) ? "Clinic authentication failed." : errorMessage);
}

public sealed record CoreAuthTokenResult(bool Succeeded, string? AccessToken, string? ErrorMessage)
{
    /// <summary>Customer the access token was issued for.</summary>
    public Guid? CustomerId { get; init; }

    public static CoreAuthTokenResult Success(string accessToken, Guid customerId) =>
        new(true, accessToken, null) { CustomerId = customerId };

    public static CoreAuthTokenResult Failure(string errorMessage) =>
        new(false, null, string.IsNullOrWhiteSpace(errorMessage) ? "Clinic access token is unavailable." : errorMessage);
}
