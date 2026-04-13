namespace InvoiceImporter.Features.Invoices.Download;

public enum InvoiceFileType { Xml, Pdf }

public record DownloadInvoiceFileQuery(Guid Id, InvoiceFileType FileType)
    : IQuery<Result<DownloadInvoiceFileResponse>>;
