using FluentAssertions;
using InvoiceImporter.SharedKernel.Common;

namespace InvoiceImporter.Tests.SharedKernel;

public class ResultTests
{
    [Fact]
    public void Success_ShouldCreateSuccessfulResult()
    {
        var result = Result.Success();

        result.IsSuccess.Should().BeTrue();
        result.Error.Should().Be(Error.None);
    }

    [Fact]
    public void Failure_ShouldCreateFailedResult()
    {
        var error = Error.NotFound("Entity not found");

        var result = Result.Failure(error);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be(error);
        result.Error.ErrorType.Should().Be(ErrorType.NotFound);
    }

    [Fact]
    public void GenericResult_Success_ShouldContainValue()
    {
        var value = "test-value";

        var result = Result<string>.Success(value);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(value);
        result.Error.Should().Be(Error.None);
    }

    [Fact]
    public void GenericResult_Failure_ShouldNotContainValue()
    {
        var error = Error.Validation("Invalid input");

        var result = Result<string>.Failure(error);

        result.IsSuccess.Should().BeFalse();
        result.Value.Should().BeNull();
        result.Error.Description.Should().Be("Invalid input");
    }

    [Fact]
    public void ImplicitConversion_FromValue_ShouldCreateSuccessResult()
    {
        Result<int> result = 42;

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(42);
    }

    [Fact]
    public void ImplicitConversion_FromError_ShouldCreateFailedResult()
    {
        Result<int> result = Error.Conflict("Duplicate entry");

        result.IsSuccess.Should().BeFalse();
        result.Error.ErrorType.Should().Be(ErrorType.Conflict);
    }

    [Fact]
    public void Success_WithError_ShouldThrow()
    {
        var act = () => new TestableResult(true, Error.Failure("oops"));

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Failure_WithNoError_ShouldThrow()
    {
        var act = () => new TestableResult(false, Error.None);

        act.Should().Throw<ArgumentException>();
    }

    private sealed class TestableResult(bool isSuccess, Error error) : Result(isSuccess, error);
}
