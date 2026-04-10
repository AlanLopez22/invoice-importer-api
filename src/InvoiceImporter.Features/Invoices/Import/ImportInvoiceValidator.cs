namespace InvoiceImporter.Features.Invoices.Import;

public class ImportInvoiceValidator : AbstractValidator<ImportInvoiceCommand>
{
    public ImportInvoiceValidator()
    {
        RuleFor(x => x.XmlContent)
            .NotEmpty()
            .WithMessage("XML file content is required.");

        RuleFor(x => x.FileName)
            .NotEmpty()
            .Must(f => f.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
            .WithMessage("File must be a .xml file.");
    }
}
