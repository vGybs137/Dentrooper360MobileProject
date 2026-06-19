namespace Clinic.Contracts.Common;

public sealed class ApiResponse<T>
{
    public bool Success { get; init; }
    public T? Data { get; init; }
    public ResponseError? Error { get; init; }
    public ApiMetaData? MetaData { get; init; }
}

public static class ApiResponse
{
    public static ApiResponse<T> Success<T>(T data) =>
        new()
        {
            Success = true,
            Data = data,
            Error = null,
            MetaData = null
        };

    public static ApiResponse<T> Fail<T>(ResponseError error) =>
        new()
        {
            Success = false,
            Data = default,
            Error = error,
            MetaData = null
        };
}