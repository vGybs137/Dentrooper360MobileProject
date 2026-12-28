namespace Clinic.Contracts.Auth;

public sealed class VerifyCustomerRequest
{
    public string? CustomerId { get; init; }

    public string? ProductId { get; init; }

    public string? InstallationId { get; init; }
}
