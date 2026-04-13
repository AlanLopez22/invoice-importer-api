namespace InvoiceImporter.Features.Invoices.Download;

public record DownloadInvoiceFileResponse(
    Stream Content,
    string ContentType,
    string FileName);
