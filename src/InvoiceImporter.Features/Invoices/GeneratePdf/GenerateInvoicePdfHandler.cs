using System.Xml;
using InvoiceImporter.Data;
using InvoiceImporter.Features.Invoices.Import;
using InvoiceImporter.Storage;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using QuestPDF.Fluent;

namespace InvoiceImporter.Features.Invoices.GeneratePdf;

public class GenerateInvoicePdfHandler(
    ApplicationDbContext dbContext,
    IStorageService storageService,
    IOptions<PdfBrandingSettings> brandingOptions,
    IWebHostEnvironment env)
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
        {
            return Error.NotFound($"Invoice '{command.Id}' was not found.");
        }

        if (invoice.XmlStorageKey is null)
        {
            return Error.Validation("Invoice XML has not been stored yet.");
        }

        // Download original XML from storage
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
        catch (Exception ex) when (ex is XmlException or InvalidOperationException
                                       or FormatException or ArgumentException)
        {
            return Error.Validation($"Failed to parse CFDI XML for PDF generation: {ex.Message}");
        }

        // Load logo images — resolve relative paths against Assets folder, fall back to absolute
        var branding = brandingOptions.Value;
        var topLogo = ResolveLogoBytes(branding.TopLogoPath, env.ContentRootPath);
        var bottomLogo = ResolveLogoBytes(branding.BottomLogoPath, env.ContentRootPath);

        // Generate PDF
        var document = new CfdiInvoiceDocument(pdfData, branding, topLogo, bottomLogo);
        var pdfBytes = document.GeneratePdf();

        // Upload PDF to storage
        var storageKey = $"invoices/{invoice.IssuedAt:yyyy/MM}/{invoice.FolioFiscal}.pdf";
        using var pdfStream = new MemoryStream(pdfBytes);
        await storageService.UploadAsync(storageKey, pdfStream, "application/pdf", cancellationToken);

        // Persist the storage key on the invoice
        var trackedInvoice = await dbContext.Invoices
            .FirstAsync(i => i.Id == command.Id, cancellationToken);

        trackedInvoice.SetPdfStorageKey(storageKey);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new GenerateInvoicePdfResponse(
            Id: invoice.Id,
            FolioFiscal: invoice.FolioFiscal,
            PdfStorageKey: storageKey);
    }

    private static byte[]? ResolveLogoBytes(string? configuredPath, string contentRootPath)
    {
        if (string.IsNullOrWhiteSpace(configuredPath))
        {
            return null;
        }

        // If the path is relative, resolve it against the Assets folder inside ContentRootPath
        var resolved = Path.IsPathRooted(configuredPath)
            ? configuredPath
            : Path.Combine(contentRootPath, "Assets", configuredPath);

        return File.Exists(resolved) ? File.ReadAllBytes(resolved) : null;
    }
}
