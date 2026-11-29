namespace ExpenseTracker.Domain.Common;

/// <summary>Outcome of an operation that can fail in an expected way.</summary>
public class Result
{
    protected Result(IReadOnlyList<Error> errors) => Errors = errors;

    public IReadOnlyList<Error> Errors { get; }

    public bool IsSuccess => Errors.Count == 0;

    public bool IsFailure => !IsSuccess;

    public static Result Success() => new([]);

    public static Result Failure(params IReadOnlyList<Error> errors) => new(EnsureHasErrors(errors));

    protected static IReadOnlyList<Error> EnsureHasErrors(IReadOnlyList<Error> errors) =>
        errors.Count > 0
            ? errors.ToArray()
            : throw new ArgumentException("A failed result needs at least one error.", nameof(errors));
}

/// <summary>Outcome that carries a value when it succeeds.</summary>
public sealed class Result<T> : Result
{
    private readonly T? _value;

    private Result(T value)
        : base([]) => _value = value;

    private Result(IReadOnlyList<Error> errors)
        : base(errors)
    {
    }

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("Cannot read the value of a failed result.");

    public static Result<T> Success(T value) => new(value);

    public static new Result<T> Failure(params IReadOnlyList<Error> errors) => new(EnsureHasErrors(errors));

    public static implicit operator Result<T>(T value) => Success(value);

    public static implicit operator Result<T>(Error error) => Failure(error);
}
