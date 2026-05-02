using InvoiceImporter.Data;
using InvoiceImporter.Notification;
using InvoiceImporter.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InvoiceImporter.Features.Invoices.Send;

public partial class SendInvoiceHandler(
    ApplicationDbContext dbContext,
    IStorageService storageService,
    IEmailSender emailSender,
    IOptions<PdfBrandingSettings> brandingOptions,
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
        $"Comprobante Fiscal CFDI — Folio {invoice.FolioFiscal.ToString().ToUpperInvariant()}";

    private string BuildBody(Domain.Invoices.Invoice invoice)
    {
        var branding = brandingOptions.Value;
        var culture = System.Globalization.CultureInfo.GetCultureInfo("es-MX");
        var companyName = branding.CompanyName ?? "InvoiceApp";
        var contactEmail = branding.Email ?? string.Empty;
        var contactPhone = branding.Phone ?? string.Empty;

        var issuedDate = invoice.IssuedAt.ToString("dd 'de' MMMM 'de' yyyy", culture);
        var subTotal = invoice.SubTotal.ToString("C2", culture);
        var total = invoice.Total.ToString("C2", culture);
        var folioUpper = invoice.FolioFiscal.ToString().ToUpperInvariant();

        var contactLine = (contactEmail, contactPhone) switch
        {
            ({ Length: > 0 }, { Length: > 0 }) =>
                $"""<a href="mailto:{contactEmail}">{contactEmail}</a> &nbsp;•&nbsp; {contactPhone}""",
            ({ Length: > 0 }, _) =>
                $"""<a href="mailto:{contactEmail}">{contactEmail}</a>""",
            (_, { Length: > 0 }) => contactPhone,
            _ => string.Empty,
        };

        return $$"""
            <!DOCTYPE html>
            <html lang="es" xmlns="http://www.w3.org/1999/xhtml">
            <head>
              <meta charset="UTF-8" />
              <meta name="viewport" content="width=device-width, initial-scale=1.0" />
              <meta http-equiv="X-UA-Compatible" content="IE=edge" />
              <title>Factura CFDI — {{companyName}}</title>
              <!--[if mso]>
              <noscript><xml><o:OfficeDocumentSettings><o:PixelsPerInch>96</o:PixelsPerInch></o:OfficeDocumentSettings></xml></noscript>
              <![endif]-->
              <style>
                * { box-sizing: border-box; margin: 0; padding: 0; }
                body, table, td, p, a, li, blockquote { -webkit-text-size-adjust: 100%; -ms-text-size-adjust: 100%; }
                table, td { border-collapse: collapse; mso-table-lspace: 0; mso-table-rspace: 0; }
                img { border: 0; height: auto; line-height: 100%; outline: none; text-decoration: none; }
                body {
                  background-color: #f2f2f2;
                  font-family: 'Segoe UI', Arial, Helvetica, sans-serif;
                  color: #1a1a1a;
                  padding: 32px 16px;
                }
                .email-wrapper { max-width: 620px; margin: 0 auto; }
                .preheader { display: none; max-height: 0; overflow: hidden; mso-hide: all; font-size: 1px; line-height: 1px; color: #f2f2f2; }
                .email-card { background: #ffffff; border-radius: 10px; overflow: hidden; border: 1px solid #e8e8e8; }
                .email-header { background-color: #c41010; padding: 30px 40px 26px; }
                .header-table { width: 100%; border-collapse: collapse; }
                .company-name { font-size: 22px; font-weight: 700; color: #ffffff; letter-spacing: -0.3px; line-height: 1.2; }
                .company-subtitle { margin-top: 5px; font-size: 11px; color: rgba(255,255,255,0.72); letter-spacing: 0.07em; text-transform: uppercase; }
                .cfdi-badge { display: inline-block; background: rgba(255,255,255,0.15); border: 1px solid rgba(255,255,255,0.3); border-radius: 5px; padding: 3px 10px; font-size: 10px; color: rgba(255,255,255,0.9); letter-spacing: 0.06em; text-transform: uppercase; margin-bottom: 6px; }
                .invoice-number { font-size: 19px; font-weight: 700; color: #ffffff; }
                .accent-stripe { height: 3px; background-color: #a30d0d; }
                .email-body { padding: 36px 40px; }
                .greeting { font-size: 15px; color: #222222; margin-bottom: 6px; }
                .intro-text { font-size: 14px; color: #666666; line-height: 1.65; margin-bottom: 30px; }
                .section-label { font-size: 11px; font-weight: 700; color: #666666; letter-spacing: 0.06em; text-transform: uppercase; margin-bottom: 12px; }
                .summary-card { border: 1px solid #f2c2c2; border-radius: 8px; overflow: hidden; margin-bottom: 28px; }
                .summary-card-header { background-color: rgba(196,16,16,0.08); padding: 11px 20px; border-bottom: 1px solid #f2c2c2; }
                .summary-card-title { font-size: 11px; font-weight: 700; color: #c41010; letter-spacing: 0.06em; text-transform: uppercase; }
                .summary-table { width: 100%; border-collapse: collapse; font-size: 13px; }
                .summary-table tr td { padding: 10px 20px; }
                .summary-table tr:nth-child(even) td { background-color: #fafafa; }
                .row-label { color: #999999; width: 50%; }
                .row-value { text-align: right; color: #333333; }
                .rfc-pill { display: inline-block; font-family: 'Courier New', Courier, monospace; font-size: 11px; font-weight: 600; letter-spacing: 0.05em; padding: 2px 9px; border-radius: 4px; }
                .rfc-emisor { background-color: rgba(196,16,16,0.08); color: #a30d0d; }
                .rfc-receptor { background-color: #f0f0f0; color: #444444; }
                .uuid-value { font-family: 'Courier New', Courier, monospace; font-size: 11px; color: #555555; letter-spacing: 0.02em; }
                .total-row { border-top: 2px solid #c41010; }
                .total-row td { padding: 13px 20px !important; }
                .total-label { font-weight: 700; font-size: 14px; color: #c41010; }
                .total-value { text-align: right; font-weight: 700; font-size: 17px; color: #c41010; }
                .attachments-table { width: 100%; border-collapse: collapse; margin-bottom: 28px; }
                .attachment-cell { width: 50%; padding: 0; vertical-align: top; }
                .attachment-cell:first-child { padding-right: 6px; }
                .attachment-cell:last-child { padding-left: 6px; }
                .attachment-card { border-radius: 8px; padding: 14px 16px; }
                .attachment-card-pdf { border: 1px solid #f2c2c2; background-color: rgba(196,16,16,0.03); }
                .attachment-card-xml { border: 1px solid #dde8f5; background-color: #f7faff; }
                .attachment-inner { display: inline-block; vertical-align: middle; }
                .attachment-name { font-size: 13px; font-weight: 700; margin-bottom: 3px; }
                .attachment-name-pdf { color: #c41010; }
                .attachment-name-xml { color: #1864ab; }
                .attachment-desc { font-size: 11px; color: #999999; }
                .sat-notice { background-color: rgba(196,16,16,0.08); border-left: 3px solid #c41010; padding: 14px 18px; border-radius: 0 6px 6px 0; margin-bottom: 30px; }
                .sat-notice-title { font-size: 11px; font-weight: 700; color: #a30d0d; letter-spacing: 0.04em; text-transform: uppercase; margin-bottom: 5px; }
                .sat-notice-text { font-size: 13px; color: #666666; line-height: 1.65; }
                .signoff-text { font-size: 14px; color: #666666; line-height: 1.65; margin-bottom: 20px; }
                .signoff-regards { font-size: 14px; color: #444444; margin-bottom: 2px; }
                .signoff-name { font-size: 15px; font-weight: 700; color: #1a1a1a; }
                .signoff-company { font-size: 14px; font-weight: 600; color: #c41010; margin-bottom: 6px; }
                .signoff-contact { font-size: 13px; color: #999999; }
                .signoff-contact a { color: #c41010; text-decoration: none; }
                .email-footer { background-color: #f7f7f7; border-top: 1px solid #e8e8e8; padding: 18px 40px; text-align: center; }
                .footer-note { font-size: 11px; color: #aaaaaa; line-height: 1.6; margin-bottom: 4px; }
                .footer-legal { font-size: 11px; color: #bbbbbb; }
                @media only screen and (max-width: 600px) {
                  body { padding: 16px 8px; }
                  .email-header { padding: 24px 24px 20px; }
                  .email-body { padding: 28px 24px; }
                  .company-name { font-size: 18px; }
                  .attachments-table, .attachment-cell { display: block; width: 100%; }
                  .attachment-cell:first-child { padding-right: 0; padding-bottom: 12px; }
                  .attachment-cell:last-child { padding-left: 0; }
                  .email-footer { padding: 16px 24px; }
                  .summary-table tr td { padding: 9px 14px; }
                }
              </style>
            </head>
            <body>
              <div class="preheader">
                CFDI {{folioUpper}} — {{companyName}}. Adjuntos: PDF y XML fiscal ante el SAT.
              </div>
              <div class="email-wrapper">
                <div class="email-card">

                  <!-- HEADER -->
                  <div class="email-header">
                    <table class="header-table">
                      <tr>
                        <td>
                          <p class="company-name">{{companyName}}</p>
                          <p class="company-subtitle">Facturación Electrónica</p>
                        </td>
                        <td style="text-align:right; vertical-align:top;">
                          <span class="cfdi-badge">CFDI 4.0</span><br/>
                          <span class="invoice-number">{{folioUpper}}</span>
                        </td>
                      </tr>
                    </table>
                  </div>

                  <!-- ACCENT STRIPE -->
                  <div class="accent-stripe"></div>

                  <!-- BODY -->
                  <div class="email-body">

                    <p class="greeting">Estimado cliente, <strong>{{invoice.Client.Name}}</strong></p>
                    <p class="intro-text">
                      Por medio del presente correo le hacemos llegar su Comprobante Fiscal Digital por Internet (CFDI),
                      emitido ante el <strong>SAT</strong> (Servicio de Administración Tributaria),
                      correspondiente al periodo de facturación actual.
                    </p>

                    <!-- Invoice Summary -->
                    <div class="summary-card">
                      <div class="summary-card-header">
                        <span class="summary-card-title">Resumen de factura</span>
                      </div>
                      <table class="summary-table">
                        <tr>
                          <td class="row-label">Folio fiscal (UUID)</td>
                          <td class="row-value"><span class="uuid-value">{{folioUpper}}</span></td>
                        </tr>
                        <tr>
                          <td class="row-label">Fecha de emisión</td>
                          <td class="row-value">{{issuedDate}}</td>
                        </tr>
                        <tr>
                          <td class="row-label">RFC Receptor</td>
                          <td class="row-value"><span class="rfc-pill rfc-receptor">{{invoice.Client.TaxId}}</span></td>
                        </tr>
                        <tr>
                          <td class="row-label">Receptor</td>
                          <td class="row-value">{{invoice.Client.Name}}</td>
                        </tr>
                        <tr>
                          <td class="row-label">Moneda</td>
                          <td class="row-value">{{invoice.Currency}}</td>
                        </tr>
                        <tr>
                          <td class="row-label">Subtotal</td>
                          <td class="row-value">{{subTotal}}</td>
                        </tr>
                        <tr class="total-row">
                          <td class="total-label">Total</td>
                          <td class="total-value">{{total}}</td>
                        </tr>
                      </table>
                    </div>

                    <!-- Attachments -->
                    <p class="section-label">Archivos adjuntos</p>
                    <table class="attachments-table">
                      <tr>
                        <td class="attachment-cell">
                          <div class="attachment-card attachment-card-pdf">
                            <p class="attachment-name attachment-name-pdf">CFDI_{{folioUpper}}.pdf</p>
                            <p class="attachment-desc">Representación impresa del CFDI</p>
                          </div>
                        </td>
                        <td class="attachment-cell">
                          <div class="attachment-card attachment-card-xml">
                            <p class="attachment-name attachment-name-xml">CFDI_{{folioUpper}}.xml</p>
                            <p class="attachment-desc">Archivo fiscal oficial — SAT</p>
                          </div>
                        </td>
                      </tr>
                    </table>

                    <!-- SAT Notice -->
                    <div class="sat-notice">
                      <p class="sat-notice-title">Importante</p>
                      <p class="sat-notice-text">
                        El archivo <strong>XML</strong> es el comprobante fiscal oficial con validez ante el SAT.
                        Consérvelo para sus registros contables. El PDF es únicamente una representación
                        impresa de referencia.
                      </p>
                    </div>

                    <!-- Sign-off -->
                    <p class="signoff-text">
                      Para cualquier aclaración o consulta relacionada con esta factura, no dude en contactar
                      a nuestro equipo de facturación. Con gusto le atenderemos.
                    </p>
                    <p class="signoff-regards">Atentamente,</p>
                    <p class="signoff-company">{{companyName}}</p>
                    {{(contactLine.Length > 0 ? $"""<p class="signoff-contact">{contactLine}</p>""" : "")}}

                  </div>

                  <!-- FOOTER -->
                  <div class="email-footer">
                    <p class="footer-note">
                      Este es un correo generado automáticamente. Por favor no responda directamente a este mensaje.
                    </p>
                    <p class="footer-legal">
                      {{companyName}}
                    </p>
                  </div>

                </div>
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
