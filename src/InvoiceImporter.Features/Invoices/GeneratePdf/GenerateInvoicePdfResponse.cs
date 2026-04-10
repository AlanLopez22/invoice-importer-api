namespace InvoiceImporter.Features.Invoices.GeneratePdf;

public record GenerateInvoicePdfResponse(
    Guid Id,
    Guid FolioFiscal,
    string PdfStorageKey);
