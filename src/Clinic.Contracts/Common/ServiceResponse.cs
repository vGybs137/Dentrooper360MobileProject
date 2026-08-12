namespace Clinic.Contracts.Common;

public sealed class ServiceResponse<T>
{
    public bool Success { get; init; }
    public T? Data { get; init; }
    public int StatusCode { get; init; }
    public IReadOnlyList<ResponseError>? Errors { get; init; }
}

public static class ServiceResponse
{
    public static ServiceResponse<T> Success<T>(T data, int statusCode) =>
        new()
        {
            Success = true,
            Data = data,
            StatusCode = statusCode,
            Errors = null,
        };

    public static ServiceResponse<T> Fail<T>(IReadOnlyList<ResponseError> errors, int statusCode) =>
        new()
        {
            Success = false,
            Data = default,
            StatusCode = statusCode,
            Errors = errors,
        };
}