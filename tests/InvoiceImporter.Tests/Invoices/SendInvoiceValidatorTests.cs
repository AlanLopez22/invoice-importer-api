using FluentAssertions;
using FluentValidation.TestHelper;
using InvoiceImporter.Features.Invoices.Send;

namespace InvoiceImporter.Tests.Invoices;

public class SendInvoiceValidatorTests
{
    private readonly SendInvoiceValidator _validator = new();

    [Fact]
    public void Validate_WithValidEmail_ShouldHaveNoErrors()
    {
        var command = new SendInvoiceCommand(Guid.NewGuid(), "client@example.com");

        var result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_WithEmptyEmail_ShouldFailWithRequiredMessage(string email)
    {
        var command = new SendInvoiceCommand(Guid.NewGuid(), email);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.RecipientEmail)
            .WithErrorMessage("Recipient email is required.");
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("missing@")]
    [InlineData("@nodomain.com")]
    [InlineData("plaintext")]
    public void Validate_WithInvalidEmailFormat_ShouldFailWithFormatMessage(string email)
    {
        var command = new SendInvoiceCommand(Guid.NewGuid(), email);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.RecipientEmail)
            .WithErrorMessage("Recipient email must be a valid email address.");
    }

    [Theory]
    [InlineData("user@domain.com")]
    [InlineData("user.name+tag@sub.domain.org")]
    public void Validate_WithVariousValidEmails_ShouldHaveNoErrors(string email)
    {
        var command = new SendInvoiceCommand(Guid.NewGuid(), email);

        var result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }
}
