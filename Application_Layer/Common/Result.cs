namespace Application_Layer.Common;

public enum ResultStatus
{
    Ok,
    Invalid,
    NotFound,
    Conflict,
    Unauthorized,
    Forbidden
}

/// <summary>
/// What a service returns: either a value or a reason it could not be produced.
/// Controllers translate the status into an HTTP code in one place (ApiControllerBase).
/// </summary>
public class Result<T>
{
    public ResultStatus Status { get; init; }

    public T? Value { get; init; }

    public string Message { get; init; } = string.Empty;

    public IReadOnlyList<string>? Errors { get; init; }

    public bool IsSuccess => Status == ResultStatus.Ok;

    public static implicit operator Result<T>(Failure failure) =>
        new() { Status = failure.Status, Message = failure.Message, Errors = failure.Errors };
}

public record Failure(ResultStatus Status, string Message, IReadOnlyList<string>? Errors = null);

public static class Result
{
    public static Result<T> Ok<T>(T value, string message = "Success") =>
        new() { Status = ResultStatus.Ok, Value = value, Message = message };

    public static Failure Invalid(string message, IReadOnlyList<string>? errors = null) => new(ResultStatus.Invalid, message, errors);

    public static Failure NotFound(string message) => new(ResultStatus.NotFound, message);

    public static Failure Conflict(string message) => new(ResultStatus.Conflict, message);

    public static Failure Unauthorized(string message) => new(ResultStatus.Unauthorized, message);

    public static Failure Forbidden(string message) => new(ResultStatus.Forbidden, message);
}
