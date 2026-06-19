namespace Clinic.Contracts.Common;

public sealed class ResponseError
{
    public required string Code { get; init; }
    public required string Message { get; init; }
}
