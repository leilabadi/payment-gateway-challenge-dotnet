namespace PaymentGateway.Application.Payments.Abstractions;

public class Result<T>
{
    public T? Value { get; }
    public ErrorDetails? Error { get; }
    public bool IsSuccess => Error is null;

    private Result(T? value, ErrorDetails? error)
    {
        Value = value;
        Error = error;
    }

    public static Result<T> Success(T value) => new(value, null);

    public static Result<T> Failure(string message, ErrorType type) => new(default, new ErrorDetails(message, type));

    public static Result<T> Failure(ErrorDetails error) => new(default, error);
}

public record ErrorDetails
(
    string Message,
    ErrorType Type
);

public enum ErrorType
{
    Unknown,
    InvalidRequest,
    Unauthorized,
    InternalServerError,
    AcquirerUnavailable,
    Conflict
}
