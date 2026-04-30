using InvoiceImporter.Data;
using InvoiceImporter.Notification;
using InvoiceImporter.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InvoiceImporter.Features.Invoices.Send;

public partial class SendInvoiceHandler(
    ApplicationDbContext dbContext,
    IStorageService storageService,
    IEmailSender emailSender,
    ILogger<SendInvoiceHandler> logger)
    : ICommandHandler<SendInvoiceCommand, Result>
{
    public async Task<Result> Handle(
        SendInvoiceCommand command,
        CancellationToken cancellationToken = default)
    {
        var invoice = await dbContext.Invoices
            .AsNoTracking()
            .Include(i => i.Client)
            .FirstOrDefaultAsync(i => i.Id == command.Id, cancellationToken);

        if (invoice is null)
        {
            InvoiceNotFound(command.Id);
            return Error.NotFound($"Invoice '{command.Id}' was not found.");
        }

        if (!command.AttachXml && !command.AttachPdf)
        {
            return Error.Validation("At least one attachment (XML or PDF) must be requested.");
        }

        if (command.AttachXml && invoice.XmlStorageKey is null)
        {
            return Error.Validation("Invoice XML has not been stored yet.");
        }

        if (command.AttachPdf && invoice.PdfStorageKey is null)
        {
            return Error.Validation(
                "Invoice PDF has not been generated yet. Call POST /invoices/{id}/pdf first.");
        }

        // Build attachments — streams are disposed after SendAsync
        var attachments = new List<EmailAttachment>();
        MemoryStream? xmlStream = null;
        MemoryStream? pdfStream = null;

        try
        {
            if (command.AttachXml)
            {
                xmlStream = await DownloadToMemoryAsync(invoice.XmlStorageKey!, cancellationToken);
                attachments.Add(new EmailAttachment(
                    $"CFDI_{invoice.FolioFiscal}.xml",
                    xmlStream,
                    "application/xml"));
            }

            if (command.AttachPdf)
            {
                pdfStream = await DownloadToMemoryAsync(invoice.PdfStorageKey!, cancellationToken);
                attachments.Add(new EmailAttachment(
                    $"CFDI_{invoice.FolioFiscal}.pdf",
                    pdfStream,
                    "application/pdf"));
            }

            var subject = BuildSubject(invoice);
            var body = BuildBody(invoice);

            SendingEmail(invoice.FolioFiscal, command.RecipientEmail, command.AttachXml, command.AttachPdf);

            await emailSender.SendAsync(
                command.RecipientEmail,
                subject,
                body,
                isBodyHtml: true,
                attachments,
                cancellationToken);

            EmailSent(invoice.FolioFiscal, command.RecipientEmail);
        }
        catch (Exception ex)
        {
            EmailFailed(ex, invoice.FolioFiscal, command.RecipientEmail);
            throw;
        }
        finally
        {
            if (xmlStream is not null)
            {
                await xmlStream.DisposeAsync();
            }
            if (pdfStream is not null)
            {
                await pdfStream.DisposeAsync();
            }
        }

        return Result.Success();
    }

    private async Task<MemoryStream> DownloadToMemoryAsync(
        string storageKey,
        CancellationToken cancellationToken)
    {
        using var source = await storageService.DownloadAsync(storageKey, cancellationToken);
        var ms = new MemoryStream();
        await source.CopyToAsync(ms, cancellationToken);
        ms.Position = 0;
        return ms;
    }

    private static string BuildSubject(Domain.Invoices.Invoice invoice) =>
        $"Comprobante Fiscal CFDI - Folio {invoice.FolioFiscal}";

    private static string BuildBody(Domain.Invoices.Invoice invoice)
    {
        var issued = invoice.IssuedAt.ToString("dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture);
        var total = invoice.Total.ToString("C2", System.Globalization.CultureInfo.GetCultureInfo("es-MX"));

        return $$"""
            <!DOCTYPE html>
            <html lang="es">
            <head>
              <meta charset="utf-8"/>
              <style>
                body { font-family: Arial, sans-serif; font-size: 14px; color: #333; }
                .header { background-color: #1F3864; color: white; padding: 16px 24px; }
                .header h1 { margin: 0; font-size: 20px; }
                .content { padding: 24px; }
                table { border-collapse: collapse; width: 100%; max-width: 600px; }
                th { text-align: left; background-color: #dce6f1; padding: 8px 12px; font-size: 12px; color: #555; }
                td { padding: 8px 12px; border-bottom: 1px solid #e0e0e0; }
                .total { font-weight: bold; font-size: 16px; }
                .footer { margin-top: 24px; font-size: 12px; color: #888; }
              </style>
            </head>
            <body>
              <div class="header">
                <h1>Comprobante Fiscal Digital (CFDI)</h1>
              </div>
              <div class="content">
                <p>Estimado/a,</p>
                <p>Se adjunta el comprobante fiscal correspondiente a la siguiente operación:</p>
                <table>
                  <tr><th>Folio Fiscal (UUID)</th><td>{{invoice.FolioFiscal.ToString().ToUpperInvariant()}}</td></tr>
                  <tr><th>Emisión</th><td>{{issued}}</td></tr>
                  <tr><th>Receptor</th><td>{{invoice.Client.Name}}</td></tr>
                  <tr><th>RFC Receptor</th><td>{{invoice.Client.TaxId}}</td></tr>
                  <tr><th>Moneda</th><td>{{invoice.Currency}}</td></tr>
                  <tr><th>Subtotal</th><td>{{invoice.SubTotal.ToString("C2", System.Globalization.CultureInfo.GetCultureInfo("es-MX"))}}</td></tr>
                  <tr><th class="total">Total</th><td class="total">{{total}}</td></tr>
                </table>
                <p class="footer">
                  Este mensaje fue generado automáticamente. Por favor no responda directamente a este correo.<br/>
                  Este documento es una representación impresa de un CFDI.
                </p>
              </div>
            </body>
            </html>
            """;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Invoice {InvoiceId} not found")]
    private partial void InvoiceNotFound(Guid invoiceId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Sending invoice {FolioFiscal} to {RecipientEmail} (attachXml={AttachXml}, attachPdf={AttachPdf})")]
    private partial void SendingEmail(Guid folioFiscal, string recipientEmail, bool attachXml, bool attachPdf);

    [LoggerMessage(Level = LogLevel.Information, Message = "Invoice {FolioFiscal} sent to {RecipientEmail}")]
    private partial void EmailSent(Guid folioFiscal, string recipientEmail);

    [LoggerMessage(Level = LogLevel.Error, Message = "Failed to send invoice {FolioFiscal} to {RecipientEmail}")]
    private partial void EmailFailed(Exception ex, Guid folioFiscal, string recipientEmail);
}
