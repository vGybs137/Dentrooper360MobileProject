namespace Clinic.Contracts.Common;

public sealed class ApiResponse<T>
{
    public bool Success { get; init; }
    public T? Data { get; init; }
    public IReadOnlyList<ResponseError>? Errors { get; init; }
    public ApiMetaData? MetaData { get; init; }
}

public static class ApiResponse
{
    public static ApiResponse<T> Success<T>(T data) =>
        new()
        {
            Success = true,
            Data = data,
            Errors = null,
            MetaData = null
        };

    public static ApiResponse<T> Fail<T>(IReadOnlyList<ResponseError> errors) =>
        new()
        {
            Success = false,
            Data = default,
            Errors = errors,
            MetaData = null
        };
}