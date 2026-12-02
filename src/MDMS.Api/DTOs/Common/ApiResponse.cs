namespace MDMS.Api.DTOs.Common;

public sealed record ApiResponse<T>(
    bool Success,
    string Message,
    T? Data)
{
    public static ApiResponse<T> Ok(
        T data,
        string message = "Operation successful.")
    {
        return new ApiResponse<T>(
            true,
            message,
            data);
    }
}