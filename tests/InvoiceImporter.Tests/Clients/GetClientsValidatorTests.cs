using FluentAssertions;
using FluentValidation.TestHelper;
using InvoiceImporter.Features.Clients.List;
using Xunit;

namespace InvoiceImporter.Tests.Clients;

public class GetClientsValidatorTests
{
    private readonly GetClientsValidator _validator = new();

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Validate_WhenPageIsZeroOrLess_ShouldFailOnPage(int page)
    {
        var query = new GetClientsQuery(Page: page);

        var result = _validator.TestValidate(query);

        result.ShouldHaveValidationErrorFor(x => x.Page);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void Validate_WhenPageSizeOutOfRange_ShouldFailOnPageSize(int pageSize)
    {
        var query = new GetClientsQuery(PageSize: pageSize);

        var result = _validator.TestValidate(query);

        result.ShouldHaveValidationErrorFor(x => x.PageSize);
    }

    [Fact]
    public void Validate_WithDefaultValues_ShouldHaveNoErrors()
    {
        var result = _validator.TestValidate(new GetClientsQuery());

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(50)]
    [InlineData(100)]
    public void Validate_WithValidPageSize_ShouldPass(int pageSize)
    {
        var query = new GetClientsQuery(PageSize: pageSize);

        var result = _validator.TestValidate(query);

        result.ShouldNotHaveValidationErrorFor(x => x.PageSize);
    }
}
