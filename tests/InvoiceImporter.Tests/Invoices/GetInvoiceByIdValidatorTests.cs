using FluentAssertions;
using FluentValidation.TestHelper;
using InvoiceImporter.Features.Invoices.GetById;
using Xunit;

namespace InvoiceImporter.Tests.Invoices;

public class GetInvoiceByIdValidatorTests
{
    private readonly GetInvoiceByIdValidator _validator = new();

    [Fact]
    public void Validate_WhenIdIsEmpty_ShouldFailOnId()
    {
        var query = new GetInvoiceByIdQuery(Guid.Empty);

        var result = _validator.TestValidate(query);

        result.ShouldHaveValidationErrorFor(x => x.Id);
    }

    [Fact]
    public void Validate_WithValidId_ShouldHaveNoErrors()
    {
        var query = new GetInvoiceByIdQuery(Guid.NewGuid());

        var result = _validator.TestValidate(query);

        result.ShouldNotHaveAnyValidationErrors();
    }
}
