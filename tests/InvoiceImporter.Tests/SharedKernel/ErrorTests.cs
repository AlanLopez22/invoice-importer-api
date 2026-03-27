using FluentAssertions;
using InvoiceImporter.SharedKernel.Common;

namespace InvoiceImporter.Tests.SharedKernel;

public class ErrorTests
{
    [Fact]
    public void None_ShouldHaveEmptyDescriptionAndNoneType()
    {
        Error.None.Description.Should().BeEmpty();
        Error.None.ErrorType.Should().Be(ErrorType.None);
    }

    [Theory]
    [InlineData(nameof(Error.Failure), ErrorType.Failure)]
    [InlineData(nameof(Error.NotFound), ErrorType.NotFound)]
    [InlineData(nameof(Error.Validation), ErrorType.Validation)]
    [InlineData(nameof(Error.Conflict), ErrorType.Conflict)]
    [InlineData(nameof(Error.AccessUnAuthorized), ErrorType.AccessUnAuthorized)]
    [InlineData(nameof(Error.AccessForbidden), ErrorType.AccessForbidden)]
    public void FactoryMethods_ShouldCreateCorrectErrorType(string methodName, ErrorType expectedType)
    {
        var method = typeof(Error).GetMethod(methodName, [typeof(string)])!;
        var error = (Error)method.Invoke(null, ["test description"])!;

        error.Description.Should().Be("test description");
        error.ErrorType.Should().Be(expectedType);
    }

    [Fact]
    public void TwoErrors_WithSameValues_ShouldBeEqual()
    {
        var error1 = Error.NotFound("not found");
        var error2 = Error.NotFound("not found");

        error1.Should().Be(error2);
    }
}
