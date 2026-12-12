namespace Cognantic.Application.Common;

public class Result<T>
{
    public bool IsSuccess { get; }
    public T Data { get; }
    public string Error { get; }
    public string Message { get; }

    protected Result(bool isSuccess, T data, string error, string message)
    {
        IsSuccess = isSuccess;
        Data = data;
        Error = error;
        Message = message;
    }

    public static Result<T> Success(T data, string message = "")
        => new(true, data, string.Empty, message);

    public static Result<T> Failure(string error)
        => new(false, default!, error, string.Empty);
}