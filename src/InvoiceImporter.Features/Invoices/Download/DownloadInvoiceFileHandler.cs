using InvoiceImporter.Data;
using InvoiceImporter.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InvoiceImporter.Features.Invoices.Download;

public partial class DownloadInvoiceFileHandler(
    ApplicationDbContext dbContext,
    IStorageService storageService,
    ILogger<DownloadInvoiceFileHandler> logger)
    : IQueryHandler<DownloadInvoiceFileQuery, Result<DownloadInvoiceFileResponse>>
{
    public async Task<Result<DownloadInvoiceFileResponse>> Handle(
        DownloadInvoiceFileQuery query,
        CancellationToken cancellationToken = default)
    {
        var invoice = await dbContext.Invoices
            .AsNoTracking()
            .Select(i => new { i.Id, i.FolioFiscal, i.XmlStorageKey, i.PdfStorageKey })
            .FirstOrDefaultAsync(i => i.Id == query.Id, cancellationToken);

        if (invoice is null)
        {
            InvoiceNotFound(query.Id);
            return Error.NotFound($"Invoice '{query.Id}' was not found.");
        }

        var (storageKey, contentType, extension) = query.FileType switch
        {
            InvoiceFileType.Xml => (invoice.XmlStorageKey, "application/xml", "xml"),
            InvoiceFileType.Pdf => (invoice.PdfStorageKey, "application/pdf", "pdf"),
            _ => throw new ArgumentOutOfRangeException(nameof(query), query.FileType, null)
        };

        if (storageKey is null)
        {
            var fileLabel = query.FileType == InvoiceFileType.Xml ? "XML" : "PDF";
            FileNotGenerated(query.Id, fileLabel);
            return Error.NotFound($"The {fileLabel} file for invoice '{query.Id}' has not been generated yet.");
        }

        DownloadingFile(invoice.FolioFiscal, storageKey);
        var stream = await storageService.DownloadAsync(storageKey, cancellationToken);
        var fileName = $"CFDI_{invoice.FolioFiscal}.{extension}";

        return new DownloadInvoiceFileResponse(stream, contentType, fileName);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Invoice {InvoiceId} not found")]
    private partial void InvoiceNotFound(Guid invoiceId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "File not available for invoice {InvoiceId}: {FileLabel} not generated yet")]
    private partial void FileNotGenerated(Guid invoiceId, string fileLabel);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Downloading file for invoice {FolioFiscal} from {StorageKey}")]
    private partial void DownloadingFile(Guid folioFiscal, string storageKey);
}
