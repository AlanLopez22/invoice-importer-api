namespace InvoiceImporter.Features.Clients.UpdateContact;

public class UpdateClientContactValidator : AbstractValidator<UpdateClientContactCommand>
{
    public UpdateClientContactValidator()
    {
        RuleFor(x => x.Id).NotEmpty();

        RuleFor(x => x.Email)
            .EmailAddress()
            .When(x => !string.IsNullOrWhiteSpace(x.Email));

        RuleFor(x => x.Phone)
            .MaximumLength(20)
            .When(x => !string.IsNullOrWhiteSpace(x.Phone));

        When(x => x.Address is not null, () =>
        {
            RuleFor(x => x.Address!.Street).NotEmpty().MaximumLength(200);
            RuleFor(x => x.Address!.ExteriorNumber).NotEmpty().MaximumLength(20);
            RuleFor(x => x.Address!.InteriorNumber).MaximumLength(20)
                .When(x => !string.IsNullOrWhiteSpace(x.Address!.InteriorNumber));
            RuleFor(x => x.Address!.Neighborhood).NotEmpty().MaximumLength(100);
            RuleFor(x => x.Address!.City).NotEmpty().MaximumLength(100);
            RuleFor(x => x.Address!.State).NotEmpty().MaximumLength(100);
            RuleFor(x => x.Address!.Country).NotEmpty().MaximumLength(100);
        });
    }
}
