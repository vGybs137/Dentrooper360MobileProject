namespace Clinic.Application.Security.Authentication;

public sealed class AuthOperatorLookupResult
{
    public AuthOperatorRecord? Operator { get; init; }

    public bool IsAmbiguous { get; init; }

    public static AuthOperatorLookupResult Missing { get; } = new();

    public static AuthOperatorLookupResult Ambiguous { get; } = new() { IsAmbiguous = true };

    public static AuthOperatorLookupResult Found(AuthOperatorRecord operatorAccount) =>
        new() { Operator = operatorAccount };
}
