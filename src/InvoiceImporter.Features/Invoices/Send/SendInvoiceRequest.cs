namespace InvoiceImporter.Features.Invoices.Send;

public record SendInvoiceRequest(
    string RecipientEmail,
    bool AttachXml = true,
    bool AttachPdf = true);
