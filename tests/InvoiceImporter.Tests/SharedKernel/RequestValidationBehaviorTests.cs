using FluentAssertions;
using FluentValidation;
using InvoiceImporter.SharedKernel;
using InvoiceImporter.SharedKernel.Commands;
using InvoiceImporter.SharedKernel.Common;

namespace InvoiceImporter.Tests.SharedKernel;

internal sealed record TestCommand(string Name) : ICommand<Result<string>>;

internal sealed class AlwaysPassValidator : AbstractValidator<TestCommand>;

internal sealed class AlwaysFailValidator : AbstractValidator<TestCommand>
{
    public AlwaysFailValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("Name is required");
    }
}

public class RequestValidationBehaviorTests
{

    [Fact]
    public async Task Handle_WithNoValidators_ShouldCallContinuation()
    {
        var behavior = new RequestValidationBehavior<TestCommand, Result<string>>(
            Enumerable.Empty<IValidator<TestCommand>>());

        var expected = Result<string>.Success("ok");

        var result = await behavior.Handle(
            new TestCommand("test"),
            () => Task.FromResult(expected),
            CancellationToken.None);

        result.Should().Be(expected);
    }

    [Fact]
    public async Task Handle_WithPassingValidator_ShouldCallContinuation()
    {
        var validator = new AlwaysPassValidator();
        var behavior = new RequestValidationBehavior<TestCommand, Result<string>>([validator]);
        var expected = Result<string>.Success("ok");

        var result = await behavior.Handle(
            new TestCommand("test"),
            () => Task.FromResult(expected),
            CancellationToken.None);

        result.Should().Be(expected);
    }

    [Fact]
    public async Task Handle_WithFailingValidator_ShouldThrowValidationException()
    {
        var validator = new AlwaysFailValidator();
        var behavior = new RequestValidationBehavior<TestCommand, Result<string>>([validator]);

        var act = () => behavior.Handle(
            new TestCommand(""),
            () => Task.FromResult(Result<string>.Success("ok")),
            CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>()
            .Where(ex => ex.Errors.Any(e => e.PropertyName == "Name"));
    }
}
