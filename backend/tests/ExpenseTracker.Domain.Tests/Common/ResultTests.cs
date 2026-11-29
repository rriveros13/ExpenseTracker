using ExpenseTracker.Domain.Common;

namespace ExpenseTracker.Domain.Tests.Common;

public class ResultTests
{
    private static readonly Error SampleError = Error.Validation("field", "sample.code", "Sample message.");

    [Fact]
    public void Success_ReturnsSuccessfulResultWithoutErrors()
    {
        var result = Result.Success();

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Failure_WithErrors_ReturnsFailedResultExposingThem()
    {
        var result = Result.Failure(SampleError);

        Assert.True(result.IsFailure);
        Assert.Equal(SampleError, Assert.Single(result.Errors));
    }

    [Fact]
    public void Failure_WithoutErrors_Throws()
    {
        Assert.Throws<ArgumentException>(() => Result.Failure());
    }

    [Fact]
    public void GenericSuccess_ExposesValue()
    {
        var result = Result<int>.Success(42);

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void GenericFailure_AccessingValue_Throws()
    {
        Result<int> result = SampleError;

        Assert.True(result.IsFailure);
        Assert.Throws<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public void GenericFailure_WithoutErrors_Throws()
    {
        Assert.Throws<ArgumentException>(() => Result<int>.Failure());
    }

    [Fact]
    public void ImplicitConversionFromValue_CreatesSuccess()
    {
        Result<string> result = "ok";

        Assert.True(result.IsSuccess);
        Assert.Equal("ok", result.Value);
    }
}
