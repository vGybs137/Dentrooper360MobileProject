namespace Clinic.Application.Security.Authentication;

public sealed class CrmCustomerValidationResult
{

    public required bool IsValid { get; init; }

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
}
