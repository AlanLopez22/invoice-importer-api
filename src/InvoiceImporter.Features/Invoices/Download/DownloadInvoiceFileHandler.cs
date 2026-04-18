using InvoiceImporter.Data;
using InvoiceImporter.Storage;
using Microsoft.EntityFrameworkCore;

namespace InvoiceImporter.Features.Invoices.Download;

public class DownloadInvoiceFileHandler(
    ApplicationDbContext dbContext,
    IStorageService storageService)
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
            return Error.NotFound($"The {fileLabel} file for invoice '{query.Id}' has not been generated yet.");
        }

        var stream = await storageService.DownloadAsync(storageKey, cancellationToken);
        var fileName = $"CFDI_{invoice.FolioFiscal}.{extension}";

        return new DownloadInvoiceFileResponse(stream, contentType, fileName);
    }
}
