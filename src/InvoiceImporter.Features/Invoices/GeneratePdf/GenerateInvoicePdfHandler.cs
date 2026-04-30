using System.Xml;
using InvoiceImporter.Data;
using InvoiceImporter.Features.Invoices.Import;
using InvoiceImporter.Storage;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QuestPDF.Fluent;

namespace InvoiceImporter.Features.Invoices.GeneratePdf;

public partial class GenerateInvoicePdfHandler(
    ApplicationDbContext dbContext,
    IStorageService storageService,
    IOptions<PdfBrandingSettings> brandingOptions,
    IWebHostEnvironment env,
    ILogger<GenerateInvoicePdfHandler> logger)
    : ICommandHandler<GenerateInvoicePdfCommand, Result<GenerateInvoicePdfResponse>>
{
    public async Task<Result<GenerateInvoicePdfResponse>> Handle(
        GenerateInvoicePdfCommand command,
        CancellationToken cancellationToken = default)
    {
        GeneratingPdf(command.Id);

        var invoice = await dbContext.Invoices
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == command.Id, cancellationToken);

        if (invoice is null)
        {
            InvoiceNotFound(command.Id);
            return Error.NotFound($"Invoice '{command.Id}' was not found.");
        }

        if (invoice.XmlStorageKey is null)
        {
            NoXmlStorageKey(command.Id);
            return Error.Validation("Invoice XML has not been stored yet.");
        }

        DownloadingXml(invoice.XmlStorageKey);
        byte[] xmlBytes;
        using (var xmlStream = await storageService.DownloadAsync(invoice.XmlStorageKey, cancellationToken))
        {
            using var ms = new MemoryStream();
            await xmlStream.CopyToAsync(ms, cancellationToken);
            xmlBytes = ms.ToArray();
        }

        CfdiPdfData pdfData;
        try
        {
            pdfData = CfdiXmlParser.ParseForPdf(xmlBytes);
            XmlParsed(command.Id, pdfData.CfdiVersion);
        }
        catch (Exception ex) when (ex is XmlException or InvalidOperationException
                                       or FormatException or ArgumentException)
        {
            XmlParseFailed(ex, command.Id, invoice.XmlStorageKey);
            return Error.Validation($"Failed to parse CFDI XML for PDF generation: {ex.Message}");
        }

        var branding = brandingOptions.Value;
        var topLogo = ResolveLogoBytes(branding.TopLogoPath, env.ContentRootPath);
        var bottomLogo = ResolveLogoBytes(branding.BottomLogoPath, env.ContentRootPath);

        try
        {
            var document = new CfdiInvoiceDocument(pdfData, branding, topLogo, bottomLogo);
            var pdfBytes = document.GeneratePdf();

            var storageKey = $"invoices/{invoice.IssuedAt:yyyy/MM}/{invoice.FolioFiscal}.pdf";
            UploadingPdf(storageKey);
            using var pdfStream = new MemoryStream(pdfBytes);
            await storageService.UploadAsync(storageKey, pdfStream, "application/pdf", cancellationToken);

            var trackedInvoice = await dbContext.Invoices
                .FirstAsync(i => i.Id == command.Id, cancellationToken);

            trackedInvoice.SetPdfStorageKey(storageKey);
            await dbContext.SaveChangesAsync(cancellationToken);

            PdfStored(command.Id, storageKey);

            return new GenerateInvoicePdfResponse(
                Id: invoice.Id,
                FolioFiscal: invoice.FolioFiscal,
                HasPdf: true);
        }
        catch (Exception ex)
        {
            PdfGenerationFailed(ex, command.Id);
            throw;
        }
    }

    private static byte[]? ResolveLogoBytes(string? configuredPath, string contentRootPath)
    {
        if (string.IsNullOrWhiteSpace(configuredPath))
        {
            return null;
        }

        var resolved = Path.IsPathRooted(configuredPath)
            ? configuredPath
            : Path.Combine(contentRootPath, "Assets", configuredPath);

        return File.Exists(resolved) ? File.ReadAllBytes(resolved) : null;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Generating PDF for invoice {InvoiceId}")]
    private partial void GeneratingPdf(Guid invoiceId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Invoice {InvoiceId} not found")]
    private partial void InvoiceNotFound(Guid invoiceId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Invoice {InvoiceId} has no XML storage key")]
    private partial void NoXmlStorageKey(Guid invoiceId);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Downloading XML from storage key {StorageKey}")]
    private partial void DownloadingXml(string storageKey);

    [LoggerMessage(Level = LogLevel.Debug, Message = "CFDI XML parsed for invoice {InvoiceId} (version {CfdiVersion})")]
    private partial void XmlParsed(Guid invoiceId, string cfdiVersion);

    [LoggerMessage(Level = LogLevel.Error, Message = "Failed to parse CFDI XML for invoice {InvoiceId} (storage key {StorageKey})")]
    private partial void XmlParseFailed(Exception ex, Guid invoiceId, string storageKey);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Uploading PDF to storage key {StorageKey}")]
    private partial void UploadingPdf(string storageKey);

    [LoggerMessage(Level = LogLevel.Information, Message = "PDF generated and stored for invoice {InvoiceId} at {StorageKey}")]
    private partial void PdfStored(Guid invoiceId, string storageKey);

    [LoggerMessage(Level = LogLevel.Error, Message = "PDF generation or upload failed for invoice {InvoiceId}")]
    private partial void PdfGenerationFailed(Exception ex, Guid invoiceId);
}
