namespace InvoiceImporter.Features.Invoices.Send;

public record SendInvoiceCommand(
    Guid Id,
    string RecipientEmail,
    bool AttachXml = true,
    bool AttachPdf = true) : ICommand<Result>;
