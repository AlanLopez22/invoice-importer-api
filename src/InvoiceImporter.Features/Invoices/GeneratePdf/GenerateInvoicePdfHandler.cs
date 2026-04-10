using System.Xml;
using InvoiceImporter.Data;
using InvoiceImporter.Features.Invoices.Import;
using InvoiceImporter.Storage;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;

namespace InvoiceImporter.Features.Invoices.GeneratePdf;

public class GenerateInvoicePdfHandler(
    ApplicationDbContext dbContext,
    IStorageService storageService)
    : ICommandHandler<GenerateInvoicePdfCommand, Result<GenerateInvoicePdfResponse>>
{
    public async Task<Result<GenerateInvoicePdfResponse>> Handle(
        GenerateInvoicePdfCommand command,
        CancellationToken cancellationToken = default)
    {
        var invoice = await dbContext.Invoices
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == command.Id, cancellationToken);

        if (invoice is null)
            return Error.NotFound($"Invoice '{command.Id}' was not found.");

        if (invoice.XmlStorageKey is null)
            return Error.Validation("Invoice XML has not been stored yet.");

        // Download original XML
        byte[] xmlBytes;
        using (var xmlStream = await storageService.DownloadAsync(invoice.XmlStorageKey, cancellationToken))
        {
            using var ms = new MemoryStream();
            await xmlStream.CopyToAsync(ms, cancellationToken);
            xmlBytes = ms.ToArray();
        }

        // Parse full PDF data from XML
        CfdiPdfData pdfData;
        try
        {
            pdfData = CfdiXmlParser.ParseForPdf(xmlBytes);
        }
        catch (Exception ex) when (ex is XmlException or InvalidOperationException or FormatException or ArgumentException)
        {
            return Error.Validation($"Failed to parse CFDI XML for PDF generation: {ex.Message}");
        }

        // Generate PDF bytes
        var document = new CfdiInvoiceDocument(pdfData);
        var pdfBytes = document.GeneratePdf();

        // Upload PDF to storage
        var storageKey = $"invoices/{invoice.IssuedAt:yyyy/MM}/{invoice.FolioFiscal}.pdf";
        using var pdfStream = new MemoryStream(pdfBytes);
        await storageService.UploadAsync(storageKey, pdfStream, "application/pdf", cancellationToken);

        // Persist the PDF storage key (requires a tracked instance)
        var trackedInvoice = await dbContext.Invoices
            .FirstAsync(i => i.Id == command.Id, cancellationToken);

        trackedInvoice.SetPdfStorageKey(storageKey);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new GenerateInvoicePdfResponse(
            Id: invoice.Id,
            FolioFiscal: invoice.FolioFiscal,
            PdfStorageKey: storageKey);
    }
}
