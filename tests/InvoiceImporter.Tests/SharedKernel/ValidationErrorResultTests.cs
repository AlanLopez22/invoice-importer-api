using FluentAssertions;
using FluentValidation.Results;
using InvoiceImporter.SharedKernel.Common;

namespace InvoiceImporter.Tests.SharedKernel;

public class ValidationErrorResultTests
{
    [Fact]
    public void Failure_ShouldCreateResultWithErrorDetails()
    {
        var details = new[]
        {
            new ValidationError("Name", "Name is required"),
            new ValidationError("Email", "Email is invalid"),
        };

        var result = ValidationErrorResult.Failure("Validation failed", details);

        result.IsSuccess.Should().BeFalse();
        result.Error.ErrorType.Should().Be(ErrorType.Validation);
        result.Error.Description.Should().Be("Validation failed");
        result.Details.Should().HaveCount(2);
        result.Details[0].Field.Should().Be("Name");
        result.Details[1].Message.Should().Be("Email is invalid");
    }

    [Fact]
    public void Failure_WithEmptyDetails_ShouldCreateResult()
    {
        var result = ValidationErrorResult.Failure("error", []);

        result.IsSuccess.Should().BeFalse();
        result.Details.Should().BeEmpty();
    }

    [Fact]
    public void ToValidationResult_ShouldConvertFluentValidationFailures()
    {
        var failures = new List<ValidationFailure>
        {
            new("Name", "Name is required"),
            new("Age", "Age must be positive"),
        };

        var result = failures.ToValidationResult("Validation failed");

        result.IsSuccess.Should().BeFalse();
        result.Details.Should().HaveCount(2);
        result.Details[0].Field.Should().Be("Name");
        result.Details[0].Message.Should().Be("Name is required");
        result.Details[1].Field.Should().Be("Age");
        result.Details[1].Message.Should().Be("Age must be positive");
    }

    [Fact]
    public void ToValidationResult_WithEmptyFailures_ShouldReturnEmptyDetails()
    {
        var failures = Enumerable.Empty<ValidationFailure>();

        var result = failures.ToValidationResult("no errors");

        result.Details.Should().BeEmpty();
    }
}
