namespace Clinic.Application.Security.Authentication;

public sealed class CrmCustomerValidationResult
{

    public required bool IsValid { get; init; }

    /// <summary>
    /// CRM could not give an answer (transport failure, timeout, server error or unreadable reply).
    /// Callers must report a retryable failure instead of rejecting the customer.
    /// </summary>
    public bool IsUnavailable { get; init; }

    public string? CustomerId { get; init; }

    public string? ProductId { get; init; }

    public static CrmCustomerValidationResult Valid(string customerId, string productId) =>
        new()
        {
            IsValid = true,
            CustomerId = customerId,
            ProductId = productId
        };

    public static CrmCustomerValidationResult Invalid() =>
        new()
        {
            IsValid = false
        };

    public static CrmCustomerValidationResult Unavailable() =>
        new()
        {
            IsValid = false,
            IsUnavailable = true
        };
}
