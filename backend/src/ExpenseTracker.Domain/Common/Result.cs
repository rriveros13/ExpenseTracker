namespace ExpenseTracker.Domain.Common;

/// <summary>Outcome of an operation that can fail in an expected way.</summary>
public class Result
{
    protected Result(IReadOnlyList<Error> errors) => throw new NotImplementedException();

    public IReadOnlyList<Error> Errors => throw new NotImplementedException();

    public bool IsSuccess => throw new NotImplementedException();

    public bool IsFailure => throw new NotImplementedException();

    public static Result Success() => throw new NotImplementedException();

    public static Result Failure(params IReadOnlyList<Error> errors) => throw new NotImplementedException();
}

/// <summary>Outcome that carries a value when it succeeds.</summary>
public sealed class Result<T> : Result
{
    private Result(IReadOnlyList<Error> errors)
        : base(errors)
    {
    }

    public T Value => throw new NotImplementedException();

    public static Result<T> Success(T value) => throw new NotImplementedException();

    public static new Result<T> Failure(params IReadOnlyList<Error> errors) => throw new NotImplementedException();

    public static implicit operator Result<T>(T value) => throw new NotImplementedException();

    public static implicit operator Result<T>(Error error) => throw new NotImplementedException();
}
