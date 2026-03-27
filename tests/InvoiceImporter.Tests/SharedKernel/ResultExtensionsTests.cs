using FluentAssertions;
using InvoiceImporter.SharedKernel.Common;
using InvoiceImporter.SharedKernel.Extensions;

namespace InvoiceImporter.Tests.SharedKernel;

public class ResultExtensionsTests
{
    [Fact]
    public void Match_OnSuccess_ShouldInvokeOnSuccess()
    {
        var result = Result.Success();

        var output = result.Match(
            onSuccess: () => "success",
            onFailure: error => $"fail: {error.Description}");

        output.Should().Be("success");
    }

    [Fact]
    public void Match_OnFailure_ShouldInvokeOnFailure()
    {
        var result = Result.Failure(Error.NotFound("not found"));

        var output = result.Match(
            onSuccess: () => "success",
            onFailure: error => $"fail: {error.Description}");

        output.Should().Be("fail: not found");
    }

    [Fact]
    public void MatchGeneric_OnSuccess_ShouldPassValue()
    {
        var result = Result<int>.Success(42);

        var output = result.Match(
            onSuccess: value => $"value: {value}",
            onFailure: error => $"fail: {error.Description}");

        output.Should().Be("value: 42");
    }

    [Fact]
    public void MatchGeneric_OnFailure_ShouldPassError()
    {
        var result = Result<int>.Failure(Error.Validation("invalid"));

        var output = result.Match(
            onSuccess: value => $"value: {value}",
            onFailure: error => $"fail: {error.Description}");

        output.Should().Be("fail: invalid");
    }
}
