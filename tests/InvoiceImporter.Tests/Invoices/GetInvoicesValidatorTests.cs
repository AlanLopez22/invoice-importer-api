using FluentAssertions;
using FluentValidation.TestHelper;
using InvoiceImporter.Features.Invoices.List;
using Xunit;

namespace InvoiceImporter.Tests.Invoices;

public class GetInvoicesValidatorTests
{
    private readonly GetInvoicesValidator _validator = new();

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_WhenPageIsZeroOrLess_ShouldFailOnPage(int page)
    {
        var query = new GetInvoicesQuery(Page: page);

        var result = _validator.TestValidate(query);

        result.ShouldHaveValidationErrorFor(x => x.Page);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void Validate_WhenPageSizeOutOfRange_ShouldFailOnPageSize(int pageSize)
    {
        var query = new GetInvoicesQuery(PageSize: pageSize);

        var result = _validator.TestValidate(query);

        result.ShouldHaveValidationErrorFor(x => x.PageSize);
    }

    [Fact]
    public void Validate_WhenToIsBeforeFrom_ShouldFailOnTo()
    {
        var query = new GetInvoicesQuery(
            From: new DateTime(2024, 6, 1),
            To: new DateTime(2024, 5, 1));

        var result = _validator.TestValidate(query);

        result.ShouldHaveValidationErrorFor(x => x.To);
    }

    [Fact]
    public void Validate_WhenToEqualsFrom_ShouldPass()
    {
        var date = new DateTime(2024, 5, 1);
        var query = new GetInvoicesQuery(From: date, To: date);

        var result = _validator.TestValidate(query);

        result.ShouldNotHaveValidationErrorFor(x => x.To);
    }

    [Fact]
    public void Validate_WithDefaultValues_ShouldHaveNoErrors()
    {
        var result = _validator.TestValidate(new GetInvoicesQuery());

        result.ShouldNotHaveAnyValidationErrors();
    }
}
