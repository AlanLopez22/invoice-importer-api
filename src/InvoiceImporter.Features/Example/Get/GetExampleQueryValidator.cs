namespace InvoiceImporter.Features.Example.GetExample;

public class GetExampleQueryValidator : AbstractValidator<GetExampleQuery>
{
    public GetExampleQueryValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
