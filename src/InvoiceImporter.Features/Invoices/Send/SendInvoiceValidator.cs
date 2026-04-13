namespace InvoiceImporter.Features.Invoices.Send;

public class SendInvoiceValidator : AbstractValidator<SendInvoiceCommand>
{
    public SendInvoiceValidator()
    {
        RuleFor(x => x.RecipientEmail)
            .NotEmpty().WithMessage("Recipient email is required.")
            .EmailAddress().WithMessage("Recipient email must be a valid email address.");
    }
}
