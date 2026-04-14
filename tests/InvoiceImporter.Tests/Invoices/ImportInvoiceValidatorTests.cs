using FluentAssertions;
using FluentValidation.TestHelper;
using InvoiceImporter.Features.Invoices.Import;

namespace InvoiceImporter.Tests.Invoices;

public class ImportInvoiceValidatorTests
{
    private readonly ImportInvoiceValidator _validator = new();

    [Fact]
    public void Validate_WithValidXmlFile_ShouldHaveNoErrors()
    {
        var command = new ImportInvoiceCommand([0x3C, 0x3F], "invoice.xml");

        var result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_WithEmptyContent_ShouldFailOnXmlContent()
    {
        var command = new ImportInvoiceCommand([], "invoice.xml");

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.XmlContent)
            .WithErrorMessage("XML file content is required.");
    }

    [Theory]
    [InlineData("invoice.pdf")]
    [InlineData("invoice")]
    [InlineData("")]
    public void Validate_WithNonXmlFileName_ShouldFailOnFileName(string fileName)
    {
        var command = new ImportInvoiceCommand([0x3C], fileName);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.FileName);
    }

    [Fact]
    public void Validate_WithXmlExtension_ShouldPassFileName()
    {
        var command = new ImportInvoiceCommand([0x3C], "CFDI_2024.xml");

        var result = _validator.TestValidate(command);

        result.ShouldNotHaveValidationErrorFor(x => x.FileName);
    }
}
