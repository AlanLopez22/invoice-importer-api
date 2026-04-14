using FluentAssertions;
using FluentValidation.TestHelper;
using InvoiceImporter.Features.Clients.UpdateContact;
using Xunit;

namespace InvoiceImporter.Tests.Clients;

public class UpdateClientContactValidatorTests
{
    private readonly UpdateClientContactValidator _validator = new();

    [Fact]
    public void Validate_WhenIdIsEmpty_ShouldFailOnId()
    {
        var command = new UpdateClientContactCommand(Guid.Empty, null, null, null);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Id);
    }

    [Fact]
    public void Validate_WithValidId_ShouldPassId()
    {
        var command = new UpdateClientContactCommand(Guid.NewGuid(), null, null, null);

        var result = _validator.TestValidate(command);

        result.ShouldNotHaveValidationErrorFor(x => x.Id);
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("missing@")]
    [InlineData("@nodomain.com")]
    public void Validate_WithInvalidEmail_ShouldFailOnEmail(string email)
    {
        var command = new UpdateClientContactCommand(Guid.NewGuid(), email, null, null);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Fact]
    public void Validate_WithNullEmail_ShouldPassEmailValidation()
    {
        var command = new UpdateClientContactCommand(Guid.NewGuid(), null, null, null);

        var result = _validator.TestValidate(command);

        result.ShouldNotHaveValidationErrorFor(x => x.Email);
    }

    [Fact]
    public void Validate_WithPhoneLongerThan20Chars_ShouldFailOnPhone()
    {
        var command = new UpdateClientContactCommand(Guid.NewGuid(), null, new string('1', 21), null);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Phone);
    }

    [Fact]
    public void Validate_WithAddress_WhenStreetIsEmpty_ShouldFailOnAddressStreet()
    {
        var address = new UpdateAddressRequest(
            Street: "",
            ExteriorNumber: "1",
            InteriorNumber: null,
            Neighborhood: "Centro",
            City: "Obregon",
            State: "Sonora");

        var command = new UpdateClientContactCommand(Guid.NewGuid(), null, null, address);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Address!.Street);
    }

    [Fact]
    public void Validate_WithValidAddress_ShouldHaveNoErrors()
    {
        var address = new UpdateAddressRequest(
            Street: "Calle Principal",
            ExteriorNumber: "123",
            InteriorNumber: null,
            Neighborhood: "Centro",
            City: "Obregon",
            State: "Sonora");

        var command = new UpdateClientContactCommand(Guid.NewGuid(), "a@b.com", "6221234567", address);

        var result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }
}
