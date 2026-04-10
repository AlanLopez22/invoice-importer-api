namespace InvoiceImporter.Features.Invoices.GetById;

public class GetInvoiceByIdValidator : AbstractValidator<GetInvoiceByIdQuery>
{
    public GetInvoiceByIdValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
