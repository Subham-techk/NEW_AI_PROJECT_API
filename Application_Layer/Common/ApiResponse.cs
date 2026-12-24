namespace Application_Layer.Common;

/// <summary>The single response envelope every endpoint returns.</summary>
public class ApiResponse<T>
{
    public bool Success { get; set; }

    public string Message { get; set; } = string.Empty;

    public T? Data { get; set; }

    public IReadOnlyList<string>? Errors { get; set; }

    public int StatusCode { get; set; }
}

public static class ApiResponse
{
    public static ApiResponse<T> Ok<T>(T? data, string message = "Success", int statusCode = 200) =>
        new() { Success = true, Message = message, Data = data, StatusCode = statusCode };

    public static ApiResponse<object> Fail(string message, int statusCode, IReadOnlyList<string>? errors = null) =>
        new() { Success = false, Message = message, StatusCode = statusCode, Errors = errors };
}
