namespace InvoiceImporter.Features.Clients.GetById;

public class GetClientByIdValidator : AbstractValidator<GetClientByIdQuery>
{
    public GetClientByIdValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
