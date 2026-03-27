namespace InvoiceImporter.Features.Example.Get;

public class GetExampleQueryValidator : AbstractValidator<GetExampleQuery>
{
    public GetExampleQueryValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
